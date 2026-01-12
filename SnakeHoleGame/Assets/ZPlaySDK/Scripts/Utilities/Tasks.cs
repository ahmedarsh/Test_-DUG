/*
    Tasks.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/
using UnityEngine;
using System.Threading;
using System.Threading.Tasks;
using System.Collections;
using ZPlaySDK.Core;

namespace ZPlaySDK.Utilites
{
    public static class Tasks
    {
        public static async Task<bool> Delay(float delay, CancellationToken cancellationToken = default)
        {
            await Task.Delay((int)(delay * 1000f), cancellationToken);
            return Application.isPlaying;
        }//Delay() end

        public static IEnumerator DelayedIE(float delay, Callback start, Callback end)
        {
            start?.Invoke();
            yield return new WaitForSeconds(delay);
            end?.Invoke();
        }//DelayedMethod() end

    }//class end

}//namespace end