using System;

namespace OBSbbs.Ortak
{
    /// <summary>
    /// IDOR veya yetkisiz veri manipülasyonu girişimlerinde fırlatılan özel istisna sınıfı.
    /// </summary>
    public class GuvenlikException : Exception
    {
        public GuvenlikException(string mesaj) : base(mesaj) { }
    }
}