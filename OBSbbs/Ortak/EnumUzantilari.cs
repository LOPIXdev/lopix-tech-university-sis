namespace OBSbbs.Ortak
{
    public static class EnumUzantilari
    {
        public static string ToAciklama(this SecimDurumu durum)
        {
            switch (durum)
            {
                case SecimDurumu.Bekliyor: return "Onay Bekliyor";
                case SecimDurumu.Onaylandi: return "Onaylandı";
                case SecimDurumu.Reddedildi: return "Reddedildi";
                default: return "Bilinmiyor";
            }
        }

        public static string ToRozetCss(this SecimDurumu durum)
        {
            switch (durum)
            {
                case SecimDurumu.Bekliyor: return "badge bg-warning text-dark";
                case SecimDurumu.Onaylandi: return "badge bg-success";
                case SecimDurumu.Reddedildi: return "badge bg-danger";
                default: return "badge bg-secondary";
            }
        }
    }
}