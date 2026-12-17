using System.Net;
using System.Net.Http.Json;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing
{
    /// <summary>
    /// Answers the calls of the web app as the CRM Adapter would, and records them, so that a component test needs no service.
    /// </summary>
    public sealed class FakeApi : HttpMessageHandler
    {
        private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _answers = [];

        public List<(string Call, string? Body)> Calls { get; } = [];

        public bool IsUnreachable { get; set; }

        public void Answer(string call, Func<HttpRequestMessage, HttpResponseMessage> answer) => _answers[call] = answer;

        public void Answer(string call, HttpStatusCode status) => Answer(call, _ => new HttpResponseMessage(status));

        public void Answer<T>(string call, T body, HttpStatusCode status = HttpStatusCode.OK) =>
            Answer(call, _ => new HttpResponseMessage(status) { Content = JsonContent.Create(body) });

        public bool WasCalled(string call) => Calls.Exists(x => x.Call == call);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var call = $"{request.Method} {request.RequestUri!.AbsolutePath}";
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((call, body));
            if (IsUnreachable)
            {
                throw new HttpRequestException("The service is not reachable.");
            }

            // answers 404 to a call that the test did not expect, as the API does for an unknown route
            return _answers.TryGetValue(call, out var answer) ? answer(request) : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }
}
