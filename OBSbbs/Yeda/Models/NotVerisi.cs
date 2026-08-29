using System.Collections.Generic;

namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Modelden ayristirilmis, Notion'a yazilmaya hazir tek bir seans notu.
    /// <see cref="Baslik"/> TARIH ONEKLIDIR ("dd.MM.yyyy — ..."); oneki
    /// SeansOzetServisi kod tarafinda ekler, modele birakilmaz.
    ///
    /// Salt POCO, tamamen RAM tabanlidir.
    /// </summary>
    public class NotVerisi
    {
        public NotVerisi()
        {
            Islemler = new List<IslemMaddesi>();
        }

        /// <summary>Tarih onekli not basligi. Asla null olmaz.</summary>
        public string Baslik { get; set; }

        /// <summary>Nota girecek islem maddeleri. Asla null olmaz.</summary>
        public List<IslemMaddesi> Islemler { get; set; }
    }
}
