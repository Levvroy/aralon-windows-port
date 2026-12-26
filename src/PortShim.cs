// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Tipe mobile yang tidak ada di UnityEngine.dll Windows 4.0.1. Nilai enum disalin dari UnityEngine.dll APK.
// Fitur Android dilaporkan tidak tersedia, bukan sukses.
using System;
namespace UnityEngine
{
    public enum iPhoneGeneration { Unknown=0, iPhone=1, iPhone3G=2, iPhone3GS=3, iPodTouch1Gen=4, iPodTouch2Gen=5, iPodTouch3Gen=6, iPad1Gen=7, iPhone4=8, iPodTouch4Gen=9, iPad2Gen=10, iPhone4S=11, iPad3Gen=12, iPhone5=13, iPodTouch5Gen=14, iPadMini1Gen=15, iPad4Gen=16, iPhoneUnknown=10001, iPadUnknown=10002, iPodTouchUnknown=10003 }
    public enum iPhoneKeyboardType { Default=0, ASCIICapable=1, NumbersAndPunctuation=2, URL=3, NumberPad=4, PhonePad=5, NamePhonePad=6, EmailAddress=7 }
    public enum iPhoneScreenOrientation { Unknown=0, Portrait=1, PortraitUpsideDown=2, LandscapeLeft=3, LandscapeRight=4, Landscape=3 }

    public class iPhoneSettings
    {
        static iPhoneScreenOrientation orientation = iPhoneScreenOrientation.LandscapeLeft;
        public static iPhoneScreenOrientation screenOrientation { get { return orientation; } set { orientation = value; } }
        public static bool screenCanDarken { set { } }
        public static string uniqueIdentifier { get { return ""; } }
        public static iPhoneGeneration generation { get { return iPhoneGeneration.Unknown; } }
    }

    // Tidak ada keyboard layar: langsung "done" dengan teks awal, tidak ada input palsu.
    public class iPhoneKeyboard
    {
        string value;
        public static bool autorotateToPortrait { set { } }
        public static bool autorotateToLandscapeLeft { set { } }
        public static bool autorotateToLandscapeRight { set { } }
        public static iPhoneKeyboard Open(string text, iPhoneKeyboardType type, bool autocorrection, bool multiline, bool secure, bool alert, string placeholder)
        { iPhoneKeyboard k = new iPhoneKeyboard(); k.value = text; return k; }
        public string text { get { return value; } }
        public bool done { get { return true; } }
    }

    public class AndroidJavaObject
    {
        internal AndroidJavaObject() { }
        static Exception No() { return new NotSupportedException("Android Java tidak tersedia di Windows"); }
        public AndroidJavaObject(string className, params object[] args) { throw No(); }
        public T GetStatic<T>(string name) { throw No(); }
        public T Get<T>(string name) { throw No(); }
        public T Call<T>(string name, params object[] args) { throw No(); }
        public void Call(string name, params object[] args) { throw No(); }
        public T CallStatic<T>(string name, params object[] args) { throw No(); }
    }
    public class AndroidJavaClass : AndroidJavaObject
    {
        public AndroidJavaClass(string className) : base(className, new object[0]) { }
    }
}
