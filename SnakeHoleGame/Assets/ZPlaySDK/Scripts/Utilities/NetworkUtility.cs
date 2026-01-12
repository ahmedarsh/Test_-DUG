using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace ZPlaySDK.Utilites
{
    public static class NetworkUtility
    {
        /// <summary>
        /// Checks whether there is an active network connection and actual internet access.
        /// </summary>
        /// <param name="timeoutSeconds">The timeout in seconds for the connectivity check.</param>
        /// <returns>True if the device has real internet access; false otherwise.</returns>
        public static async Task<bool> IsInternetAvailableAsync(int timeoutSeconds = 5)
        {
            // Quick early exit: no active network at all
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return false;

            // Use a lightweight endpoint that returns HTTP 204 (no content)
            const string testUrl = "https://www.gstatic.com/generate_204";

            using (UnityWebRequest request = UnityWebRequest.Head(testUrl))
            {
                request.timeout = timeoutSeconds;
                var operation = request.SendWebRequest();

                // Await completion asynchronously
                while (!operation.isDone)
                    await Task.Yield();

    #if UNITY_2020_2_OR_NEWER
                return request.result == UnityWebRequest.Result.Success;
    #else
                return !request.isNetworkError && !request.isHttpError;
    #endif
            }
        }
    }
    
}

