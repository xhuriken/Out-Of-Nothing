using System;
using System.IO;
using System.Net;
using System.Text;

/// <summary>
/// Small requests to a program of the same computer. It never talks to another one.
/// </summary>
public static class LocalHttp
{
    /// <summary>
    /// Sends a request and gives the text of the answer. Throws when nobody answers.
    /// </summary>
    /// <param name="body">JSON. Null without one.</param>
    /// <param name="timeout">In milliseconds.</param>
    public static string Send(string method, string url, string body, int timeout = 800)
    {
        Uri uri = new Uri(url);
        if (!uri.IsLoopback) throw new InvalidOperationException($"{uri.Host} is not this computer");

        HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
        request.Method = method;
        request.Proxy = null;
        request.Timeout = timeout;
        request.ReadWriteTimeout = timeout;
        request.AllowAutoRedirect = false;
        request.ServicePoint.Expect100Continue = false;
        request.ServicePoint.UseNagleAlgorithm = false;
        if (body != null)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            request.ContentType = "application/json";
            request.ContentLength = bytes.Length;
            using Stream stream = request.GetRequestStream();
            stream.Write(bytes, 0, bytes.Length);
        }

        using WebResponse response = request.GetResponse();
        using StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
