using System;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Aetherwing.Client.Network
{
    /// <summary>让 UnityWebRequest 支持 await。</summary>
    public static class AsyncOperationExtensions
    {
        public static TaskAwaiter GetAwaiter(this AsyncOperation op)
        {
            var tcs = new TaskCompletionSource<object>();
            op.completed += _ => tcs.SetResult(null);
            return ((Task)tcs.Task).GetAwaiter();
        }
    }

    /// <summary>服务端统一响应包。</summary>
    [Serializable]
    public class ApiResponse<T>
    {
        public int code;
        public string message;
        public T data;
        public bool Ok => code == 0;
    }

    /// <summary>HTTP 客户端：统一 BaseUrl / Token / JSON 序列化 / 错误处理。</summary>
    public static class ApiClient
    {
        public static string BaseUrl = "http://localhost:5000";
        public static string Token;

        public static event Action<string> OnError;

        public static async Task<ApiResponse<T>> PostAsync<T>(string path, object body)
        {
            string json = body != null ? JsonConvert.SerializeObject(body) : "{}";
            using var req = new UnityWebRequest(BaseUrl + path, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(Token))
                req.SetRequestHeader("Authorization", "Bearer " + Token);

            await req.SendWebRequest();
            return Parse<T>(req, path);
        }

        public static async Task<ApiResponse<T>> GetAsync<T>(string path)
        {
            using var req = UnityWebRequest.Get(BaseUrl + path);
            if (!string.IsNullOrEmpty(Token))
                req.SetRequestHeader("Authorization", "Bearer " + Token);

            await req.SendWebRequest();
            return Parse<T>(req, path);
        }

        private static ApiResponse<T> Parse<T>(UnityWebRequest req, string path)
        {
            if (req.result != UnityWebRequest.Result.Success && string.IsNullOrEmpty(req.downloadHandler.text))
            {
                var netErr = new ApiResponse<T> { code = -1, message = $"网络错误: {req.error}" };
                Debug.LogWarning($"[Api] {path} → {req.error}");
                OnError?.Invoke(netErr.message);
                return netErr;
            }

            try
            {
                var resp = JsonConvert.DeserializeObject<ApiResponse<T>>(req.downloadHandler.text);
                if (resp == null)
                    return new ApiResponse<T> { code = -2, message = "响应解析失败" };
                if (!resp.Ok)
                {
                    Debug.LogWarning($"[Api] {path} → [{resp.code}] {resp.message}");
                    OnError?.Invoke(resp.message);
                }
                return resp;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Api] {path} 解析异常: {ex.Message}\n{req.downloadHandler.text}");
                var err = new ApiResponse<T> { code = -2, message = "响应解析失败" };
                OnError?.Invoke(err.message);
                return err;
            }
        }
    }
}
