using Miki1106.WebHandling;
using Miki1106.WebHandling.Static;
using SmallWebServer.Properties;
using System.Net;
using System.Net.Sockets;
using System.Reflection;


namespace SmallWebServer
{
    internal class Program
    {
        public static void PrintLocalIPAddresses()
        {
            IPHostEntry host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (IPAddress ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    Console.WriteLine("http://" + ip);
                }
            }
        }

        static void Main()
        {
            Logger logger = new(Console.Out, Console.Error);
            Console.SetOut(logger);
            Console.SetError(logger);
            Console.CancelKeyPress += (sender, e) =>
            {
                Console.WriteLine("Ctrl+C pressed!");
                e.Cancel = true;
                Listener.Stop();
            };

            PrintLocalIPAddresses();
            WebHandler.debug = true;
            WebHandler handler = new("");
            handler.AddListener("/", context =>
            {
                return new HtmlResponse(Resources.Index);
            });

            LoadAssembly(typeof(Program).Assembly);

            if (Directory.Exists("addons"))
            {
                foreach (string file in Directory.GetFiles("addons"))
                {
                    switch (Path.GetExtension(file).ToLower())
                    {
                        case ".dll":
                            string fullPath = Path.GetFullPath(file);
                            LoadAssembly(new PluginLoadContext(fullPath).LoadFromAssemblyPath(fullPath));
                            break;
                        case ".txt":
                            LoadFromTextFile(file);
                            break;
                        default:
                            Console.WriteLine("Unknown file: " + file);
                            break;

                    }
                }
            }

            StaticWebHandler.StaticWeb();
            Listener.Start();
            Listener.Join();
        }

        private static void LoadFromTextFile(string textFile)
        {
            Console.WriteLine("Loading from txt file: " + Path.GetFileName(textFile));
            foreach (string path in File.ReadAllLines(textFile))
            {
                if (File.Exists(path) && Path.GetExtension(path).Equals(".dll", StringComparison.CurrentCultureIgnoreCase))
                {
                    string fullPath = Path.GetFullPath(path);
                    LoadAssembly(new PluginLoadContext(fullPath).LoadFromAssemblyPath(fullPath));
                }
            }
        }

        private static void LoadAssembly(Assembly assembly)
        {
            Console.WriteLine("Loading " + assembly.GetName().Name + "...");
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsSealed == false) continue;
                if (type.IsClass == false) continue;

                foreach (MethodInfo method in type.GetRuntimeMethods())
                {
                    if (method.IsStatic == false) continue;

                    RunWebAttribute? attribute = method.GetCustomAttribute<RunWebAttribute>();

                    if (attribute == null)
                        continue;

                    Console.WriteLine(method.Name + " from " + type.Name);
                    method.Invoke(null, null);
                }
            }
        }
    }
}
