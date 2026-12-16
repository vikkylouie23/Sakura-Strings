// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;
namespace Sakura {
public static class Apollo {
#if SAKURA_COREAUDIO && (UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX)
    public const string Device="MIC 1";
    private const string Lib="SakuraInput";
    [DllImport(Lib)] public static extern int SGAvailable();
    [DllImport(Lib)] public static extern int SGLabel(string text,[Out] byte[] rgba,int capacity);
    [DllImport(Lib)] public static extern int SGRoutes([Out] byte[] dst,int capacity);
    [DllImport(Lib)] public static extern int SGSelect(string base64,int channel);
    [DllImport(Lib)] public static extern int SGPermission(int ask);
    [DllImport(Lib)] public static extern int SGOpen();
    [DllImport(Lib)] public static extern int SGError();
    [DllImport(Lib)] public static extern int SGRead([Out] float[] buffer,int max,out double age);
    [DllImport(Lib)] public static extern void SGClose();
#else
    public const string Device="系统输入";
    static UnityEngine.AudioClip ring;
    static UnityEngine.AsyncOperation request;
    static float[] block;
    static int read;
    public static int SGAvailable()=>1; // Ask for permission on Connect, before enumerating inputs.
    public static int SGError()=>-1;
    public static int SGPermission(int ask){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))return 1;
        if(ask>0)UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
        return 0;
#else
        var mic=UnityEngine.UserAuthorization.Microphone;
        if(UnityEngine.Application.HasUserAuthorization(mic))return 1;
        if(ask>0)request=UnityEngine.Application.RequestUserAuthorization(mic);
        return request!=null&&request.isDone?-1:0;
#endif
    }
    public static int SGOpen(){
        SGClose();
        if(UnityEngine.Microphone.devices.Length==0)return 0;
        ring=UnityEngine.Microphone.Start(null,true,1,48000);
        if(!ring)return 0;
        read=0;block=new float[128*ring.channels];
        return ring.frequency;
    }
    public static int SGRead(float[] dst,int max,out double age){
        age=0;
        if(!ring||max<128)return 0;
        int pos=UnityEngine.Microphone.GetPosition(null);
        if(pos<0)return 0;
        int count=(pos-read+ring.samples)%ring.samples;
        if(count<128)return 0;
        age=(double)count/ring.frequency;
        if(!ring.GetData(block,read))return 0;
        for(int i=0;i<128;i++)dst[i]=block[i*ring.channels];
        read=(read+128)%ring.samples;
        return 128;
    }
    public static void SGClose(){
        if(ring){UnityEngine.Microphone.End(null);UnityEngine.Object.Destroy(ring);ring=null;}
    }
#endif
}
}
