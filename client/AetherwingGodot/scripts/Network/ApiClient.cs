using System;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Newtonsoft.Json;
// 显式别名：Godot 也有 Godot.HttpClient/HttpMethod，与 System.Net.Http 同名冲突，这里指定用 .NET 标准库。
using HttpClient = System.Net.Http.HttpClient;
using HttpRequestMessage = System.Net.Http.HttpRequestMessage;
using HttpMethod = System.Net.Http.HttpMethod;
using StringContent = System.Net.Http.StringContent;

namespace Aetherwing.Godot.Network
{
    /// <summary>服务端统一响应包。code=0 成功，非0为业务错误码。</summary>
    public class ApiResponse<T>
    {
        public int code;
        public string message;
        public T data;
        public bool Ok => code == 0;
    }

    /// <summary>
    /// HTTP 客户端：统一 BaseUrl / Token / JSON 序列化 / 错误处理。
    /// 从 Unity 版重写：UnityWebRequest → System.Net.Http.HttpClient（Godot/.NET 标准）。
    /// </summary>
    public static class ApiClient
    {
        public static string BaseUrl = "http://localhost:5000";
        public static string Token;

        public static event Action<string> OnError;

        // 单例 HttpClient（.NET 推荐复用，避免 socket 耗尽）
        private static readonly HttpClient _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        public static async Task<ApiResponse<T>> PostAsync<T>(string path, object body)
        {
            string json = body != null ? JsonConvert.SerializeObject(body) : "{}";
            using var req = new HttpRequestMessage(HttpMethod.Post, BaseUrl + path)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            return await SendAsync<T>(req, path);
        }

        public static async Task<ApiResponse<T>> GetAsync<T>(string path)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, BaseUrl + path);
            return await SendAsync<T>(req, path);
        }

        private static async Task<ApiResponse<T>> SendAsync<T>(HttpRequestMessage req, string path)
        {
            if (!string.IsNullOrEmpty(Token))
                req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + Token);

            string text;
            try
            {
                using var resp = await _http.SendAsync(req);
                text = await resp.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                var netErr = new ApiResponse<T> { code = -1, message = $"网络错误: {ex.Message}" };
                GD.PushWarning($"[Api] {path} → {ex.Message}");
                OnError?.Invoke(netErr.message);
                return netErr;
            }

            return Parse<T>(text, path);
        }

        private static ApiResponse<T> Parse<T>(string text, string path)
        {
            if (string.IsNullOrEmpty(text))
                return new ApiResponse<T> { code = -2, message = "空响应" };

            try
            {
                var resp = JsonConvert.DeserializeObject<ApiResponse<T>>(text);
                if (resp == null)
                    return new ApiResponse<T> { code = -2, message = "响应解析失败" };
                if (!resp.Ok)
                {
                    GD.PushWarning($"[Api] {path} → [{resp.code}] {resp.message}");
                    OnError?.Invoke(resp.message);
                }
                return resp;
            }
            catch (Exception ex)
            {
                GD.PushError($"[Api] {path} 解析异常: {ex.Message}\n{text}");
                var err = new ApiResponse<T> { code = -2, message = "响应解析失败" };
                OnError?.Invoke(err.message);
                return err;
            }
        }
    }
}
