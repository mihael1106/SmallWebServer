using Miki1106.WebHandling;
using Miki1106.WebHandling.Response;
using System.Net;
using System.Text;

namespace SmallWebServer
{
    public class HtmlResponse(string html) : ListenerResponse
    {
        public override Stream GetResponse(HttpListenerContext context)
        {
            context.Response.ContentType = "text/html";
            return new ByteResponse(Encoding.UTF8.GetBytes(html)).GetResponse(context);
        }
    }
}
