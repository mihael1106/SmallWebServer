using System.Text;

namespace SmallWebServer
{
    internal class Logger : TextWriter
    {
        private readonly TextWriter originalOut;
        private readonly TextWriter originalErrOut;

        public Logger(TextWriter originalOut, TextWriter originalErrOut)
        {
            this.originalOut = originalOut;
            this.originalErrOut = originalErrOut;
        }

        public override Encoding Encoding => originalOut.Encoding;

        public override void WriteLine(string? value)
        {
            originalOut.WriteLine(FormatLogMessage(value));
        }

        public override void WriteLine(string format, params object?[] arg)
        {
            originalOut.WriteLine(FormatLogMessage(string.Format(format, arg)));
        }

        public override void Write(string? value)
        {
            originalOut.Write(value);
        }

        private static string FormatLogMessage(string? message)
        {
            return $"[{DateTime.Now:dd.MM.yyyy HH:mm:ss}] {message}";
        }
    }
}
