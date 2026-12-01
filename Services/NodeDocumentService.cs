using RIoT2.Core;
using RIoT2.Core.Models;
using RIoT2.Core.Utils;

namespace RIoT2.Net.Orchestrator.Services
{
    /// <summary>What <see cref="NodeDocumentService"/> got: the HTTP status for the UI and, when it succeeded, the content.</summary>
    public sealed record NodeDocumentResult<T>(int StatusCode, T? Value, string? ContentType = null, string? Message = null)
    {
        public bool Succeeded => StatusCode == StatusCodes.Status200OK;
    }

    /// <summary>
    /// Passes a node's documents (Core 2.5.0: <see cref="Constants.ApiNodeDocumentsUrl"/>), such as the monthly charging
    /// cost report, to the UI, which reaches the orchestrator only. Names are checked here too; a node that is offline or
    /// unknown is <c>404</c>, one that doesn't answer or fails <c>502</c>.
    /// </summary>
    public sealed class NodeDocumentService
    {
        /// <summary>The largest document passed on.</summary>
        public const long MaxDocumentBytes = 20 * 1024 * 1024;

        private readonly IOnlineNodeService _nodes;
        private readonly IHttpClientFactory? _clients;
        private readonly ILogger<NodeDocumentService> _logger;

        public NodeDocumentService(IOnlineNodeService nodes, ILogger<NodeDocumentService> logger, IHttpClientFactory? clients = null)
        {
            _nodes = nodes;
            _logger = logger;
            _clients = clients;
        }

        public async Task<NodeDocumentResult<List<NodeDocument>>> ListAsync(string nodeId, CancellationToken cancellationToken)
        {
            if (NodeUrl(nodeId) is not string baseUrl)
                return new(StatusCodes.Status404NotFound, null, Message: $"Node {nodeId} isn't online.");
            try
            {
                using var client = Client();
                using var response = await client.GetAsync(baseUrl + Constants.ApiNodeDocumentsUrl, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return Failed<List<NodeDocument>>(nodeId, (int)response.StatusCode);
                var documents = Json.Deserialize<List<NodeDocument>>(await response.Content.ReadAsStringAsync(cancellationToken)) ?? [];
                return new(StatusCodes.Status200OK, documents.Where(d => NodeDocuments.IsValidName(d.Name)).ToList());
            }
            catch (Exception x) when ((x is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(x, "Could not list the documents of node {NodeId}.", nodeId);
                return new(StatusCodes.Status502BadGateway, null, Message: "The node didn't answer.");
            }
        }

        public async Task<NodeDocumentResult<byte[]>> GetAsync(string nodeId, string name, CancellationToken cancellationToken)
        {
            if (!NodeDocuments.IsValidName(name))
                return new(StatusCodes.Status400BadRequest, null, Message: "Not a document name.");
            if (NodeUrl(nodeId) is not string baseUrl)
                return new(StatusCodes.Status404NotFound, null, Message: $"Node {nodeId} isn't online.");
            try
            {
                using var client = Client();
                var url = baseUrl + Constants.ApiNodeDocumentUrl.Replace("{name}", Uri.EscapeDataString(name), StringComparison.Ordinal);
                using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return Failed<byte[]>(nodeId, (int)response.StatusCode);
                if (response.Content.Headers.ContentLength > MaxDocumentBytes)
                    return new(StatusCodes.Status502BadGateway, null, Message: "The document is too large.");
                var content = await ReadAsync(response.Content, cancellationToken);
                if (content == null)
                    return new(StatusCodes.Status502BadGateway, null, Message: "The document is too large.");
                return new(StatusCodes.Status200OK, content, NodeDocuments.GetContentType(name));
            }
            catch (Exception x) when ((x is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(x, "Could not download document {Name} from node {NodeId}.", name, nodeId);
                return new(StatusCodes.Status502BadGateway, null, Message: "The node didn't answer.");
            }
        }

        private string? NodeUrl(string nodeId)
        {
            var url = _nodes.OnlineNodes.FirstOrDefault(x => x.Id == nodeId)?.OnlineNodeSettings?.NodeBaseUrl;
            return string.IsNullOrWhiteSpace(url) ? null : url.TrimEnd('/');
        }

        private NodeDocumentResult<T> Failed<T>(string nodeId, int status)
        {
            if (status == StatusCodes.Status404NotFound)
                return new(StatusCodes.Status404NotFound, default, Message: "The node has no such document, or no documents (Core 2.5.0).");
            _logger.LogWarning("Node {NodeId} answered {Status} for its documents.", nodeId, status);
            return new(StatusCodes.Status502BadGateway, default, Message: $"The node answered {status}.");
        }

        private HttpClient Client() =>
            _clients?.CreateClient(OnlineNodeService.HttpClientName) ?? new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        // At most MaxDocumentBytes, whatever the node claims.
        private static async Task<byte[]?> ReadAsync(HttpContent content, CancellationToken cancellationToken)
        {
            await using var stream = await content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxDocumentBytes)
                    return null;
                buffer.Write(chunk, 0, read);
            }
            return buffer.ToArray();
        }
    }
}
