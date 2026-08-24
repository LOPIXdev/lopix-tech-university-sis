namespace OBSbbs.Models.ViewModels
{
    // 6.2.1 Sütunları
    public class DanisanOgrenciViewModel
    {
        public int OgrenciID { get; set; }
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public short? Sinif { get; set; }

        public int SecilenDersSayisi { get; set; }
        public int ToplamKredi { get; set; }
        public int BekleyenOnaySayisi { get; set; }
    }
}