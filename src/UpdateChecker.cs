using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace GameTune
{
    public sealed class UpdateResult
    {
        public Version Latest;
        public bool IsNewer;
        public string Error;
    }

    /// <summary>Looks up the latest published GitHub release. Never downloads or runs anything.</summary>
    public static class UpdateChecker
    {
        public const string ReleasesPage = "https://github.com/green3x/GameTune/releases/latest";
        private const string ApiUrl = "https://api.github.com/repos/green3x/GameTune/releases/latest";

        public static Version Current
        {
            get { return Normalize(Assembly.GetExecutingAssembly().GetName().Version); }
        }

        /// <summary>The callback runs on a worker thread.</summary>
        public static void CheckAsync(Action<UpdateResult> done)
        {
            ThreadPool.QueueUserWorkItem(delegate { done(Check()); });
        }

        private static UpdateResult Check()
        {
            UpdateResult result = new UpdateResult();
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(ApiUrl);
                request.UserAgent = "GameTune"; // GitHub rejects requests without it
                request.Accept = "application/vnd.github+json";
                request.Timeout = 10000;

                string json;
                using (WebResponse response = request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    json = reader.ReadToEnd();

                Dictionary<string, object> data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                string tag = Convert.ToString(data["tag_name"]).Trim().TrimStart('v', 'V');
                result.Latest = Normalize(new Version(tag));
                result.IsNewer = result.Latest > Current;
            }
            catch (WebException ex)
            {
                HttpWebResponse http = ex.Response as HttpWebResponse;
                result.Error = http != null && http.StatusCode == HttpStatusCode.NotFound
                    ? "На GitHub пока нет опубликованных релизов."
                    : "Не удалось связаться с GitHub: " + ex.Message;
            }
            catch (Exception ex)
            {
                result.Error = "Не удалось проверить обновления: " + ex.Message;
            }
            return result;
        }

        private static Version Normalize(Version v)
        {
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
        }
    }
}
