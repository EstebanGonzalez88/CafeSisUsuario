using System;

namespace UserCafeSis.Models
{
    // En Models/TransaccionModel.cs
    public class TransaccionModel
    {
        public int TransaccionID { get; set; }
        public string Producto { get; set; }
        public decimal Total { get; set; }
        public DateTime Fecha { get; set; }
    }
}
