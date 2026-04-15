using Miki1106.WebHandling;
using Miki1106.WebHandling.Form;
using Miki1106.WebHandling.Response;
using SmallWebServer.Properties;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmallWebServer
{
    public static class UploadWeb
    {
        [RunWeb]
        public static void RunUploadWeb()
        {
            WebHandler uploadHandler = new("/upload");
            uploadHandler.AddListener("/", context =>
            {
                return new HtmlResponse(Resources.Upload);
            });

            uploadHandler.AddListener("/upload", context =>
            {
                long time5 = DateTime.Now.Ticks;
                byte[] formData;
                using (Stream requestStream = context.Request.InputStream)
                using (MemoryStream ms = new())
                {
                    requestStream.CopyTo(ms);
                    formData = ms.ToArray();
                }

                long time = DateTime.Now.Ticks;
                FormParser parser = new FormParser(formData);
                long time2 = DateTime.Now.Ticks;
                FormFileInfo[] files = parser.GetData("file", new FilesMapping());
                long time3 = DateTime.Now.Ticks;
                int fileCount = 0;
                if (files != null)
                {
                    foreach (FormFileInfo file in files)
                    {
                        if (file != null)
                        {
                            string filePath = Path.Combine("static", "misc", Path.GetFileName(file.FileName));
                            if (File.Exists(filePath))
                            {
                                continue;
                            }
                            Console.WriteLine("Got: " + file.FileName);
                            if (!Directory.Exists(Path.Combine("static", "misc")))
                            {
                                Directory.CreateDirectory(Path.Combine("static", "misc"));
                            }
                            File.WriteAllBytes(filePath, file.Data);
                            fileCount++;
                        }
                        else
                        {
                            Console.WriteLine("A file was null");
                        }
                    }
                }
                else
                {
                    Console.WriteLine("Coudlnt find any sent files!");
                }
                long time4 = DateTime.Now.Ticks;

                Console.WriteLine("Network time: " + new TimeSpan(time - time5).TotalMilliseconds.ToString("0.##") + "ms");
                Console.WriteLine("Parse time: " + new TimeSpan(time2 - time).TotalMilliseconds.ToString("0.##") + "ms");
                Console.WriteLine("File Parse time: " + new TimeSpan(time3 - time2).TotalMilliseconds.ToString("0.##") + "ms");
                Console.WriteLine("Write time: " + new TimeSpan(time4 - time3).TotalMilliseconds.ToString("0.##") + "ms");

                string[] array = ["B", "kB", "MB", "GB", "TB"];
                double num2 = parser.GetRequest().Length;
                int num3 = 0;
                while (num2 >= 1024.0 && num3 < array.Length - 1)
                {
                    num3++;
                    num2 /= 1024.0;
                }

                string newValue = $"{num2:0.##} {array[num3]}";

                Console.WriteLine("Request size: " + newValue);

                return new HtmlResponse($"Succesfully uploaded {fileCount} files.");
            });

            uploadHandler.AddListener("/stream", context =>
            {
                long time = DateTime.Now.Ticks;
                if (context.Request.QueryString["p"] == null)
                {
                    return new UploadResponse(UploadStatus.Fail, "Wrong password.", DateTime.Now.Ticks - time);
                }
                if (context.Request.QueryString["p"] != "p")
                {
                    return new UploadResponse(UploadStatus.Fail, "Wrong password.", DateTime.Now.Ticks - time);
                }
                if (context.Request.QueryString["f"] == null)
                {
                    return new UploadResponse(UploadStatus.Fail, "No file name provided.", DateTime.Now.Ticks - time);
                }

                string dir = context.Request.QueryString["dir"];
                dir = dir == null ? "" : Uri.UnescapeDataString(dir);
                string path = Path.GetFullPath(Path.Combine("static", "misc", dir));

                if (!path.StartsWith(Path.GetFullPath(Path.Combine("static", "misc")), StringComparison.OrdinalIgnoreCase))
                {
                    return new UploadResponse(UploadStatus.InvalidRequest, "Invalid file directory.", DateTime.Now.Ticks - time);
                }

                string filename = Path.GetFileName(Uri.UnescapeDataString(context.Request.QueryString["f"]));
                string filePath = Path.Combine("static", "misc", dir, filename);

                bool keep = bool.TryParse(context.Request.QueryString["overwrite"], out bool tmp) && tmp;

                if (File.Exists(filePath) && !keep)
                {
                    return new UploadResponse(UploadStatus.AlreadyExists, "File already exists.", DateTime.Now.Ticks - time);
                }

                Console.WriteLine($"Streaming file \"{filename}\".");
                if (!Directory.Exists(path))
                    Directory.CreateDirectory(path);
                bool deleteFile = false;
                Exception exc = null;
                long time1 = DateTime.Now.Ticks;
                using (FileStream stream = File.Open(filePath, FileMode.Create))
                {
                    try
                    {
                        context.Request.InputStream.CopyTo(stream, 1048576);
                    }
                    catch (HttpListenerException e)
                    {
                        Console.WriteLine($"HttpListenerException (code {e.ErrorCode}): {e.Message}");
                        Console.WriteLine("Marking for deletion");
                        deleteFile = true;
                        exc = e;
                    }
                }
                long time2 = DateTime.Now.Ticks;

                if (deleteFile)
                {
                    try
                    {
                        File.Delete(filePath);
                        Console.WriteLine("Deleted invalid file.");
                    }
                    catch (Exception)
                    {
                        Console.WriteLine("Failed to delete invalid file.");
                    }
                    return new UploadResponse(UploadStatus.Fail, exc.Message, DateTime.Now.Ticks - time);
                }
                Console.WriteLine("Writing took: " + new TimeSpan(time2 - time1).TotalMilliseconds.ToString("0.##") + "ms");
                return new UploadResponse(UploadStatus.Success, $"Succesfully uploaded \"{filename}\".", time2 - time);
            });
        }

        public enum UploadStatus
        {
            Success,
            Fail,
            AlreadyExists,
            InvalidRequest
        }

        public class UploadResponse : ListenerResponse
        {
            private static readonly JsonSerializerOptions options = new()
            {
                IncludeFields = true,
                WriteIndented = true,
                Converters = {
                        new JsonStringEnumConverter()
                    }
            };

            private UploadJson json = new UploadJson();
            public UploadResponse(UploadStatus status, string message, long time)
            {
                json.status = status;
                json.message = message;
                json.time = time;
            }

            private UploadResponse()
            {

            }

            public override Stream GetResponse(HttpListenerContext context)
            {
                context.Response.ContentEncoding = Encoding.UTF8;
                return new ByteResponse(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(json, options))).GetResponse(context);
            }

            private class UploadJson
            {
                public UploadStatus status;
                public string message;
                public long time;
            }
        }
    }
}
