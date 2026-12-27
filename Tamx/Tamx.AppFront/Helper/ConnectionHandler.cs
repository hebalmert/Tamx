using System.Net;

namespace Tamx.AppFront.Helper;

//Todas las llamadas pasan por aqui: si el servidor no responde, en lugar de una excepcion
//que tumba la pantalla se devuelve una respuesta de error que HttpResponseHandler avisa.
public class ConnectionHandler : DelegatingHandler
{
    public const string NoConnection = "NoConnection";

    //Menor que el limite de HttpClient (100 s) para poder avisar antes de que este corte
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(90);

    public ConnectionHandler() : base(new HttpClientHandler())
    {
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Limit);

        try
        {
            return await base.SendAsync(request, limit.Token);
        }
        catch (HttpRequestException)
        {
            return Unavailable(request);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            //Se agoto el tiempo de espera. Si cancelo quien llamo, la excepcion sigue su curso
            return Unavailable(request);
        }
    }

    private static HttpResponseMessage Unavailable(HttpRequestMessage request)
    {
        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            ReasonPhrase = NoConnection,
            RequestMessage = request
        };
    }
}
