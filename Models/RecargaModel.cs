using System;

namespace UserCafeSis.Models
{
    public class RecargaModel
    {
        public int RecargaID { get; set; }
        public decimal Monto { get; set; }
        public string Metodo { get; set; }
        public DateTime Fecha { get; set; }
    }
}
