using System;
namespace UserCafeSis.Models
{
    public class UsuarioModel
    {
        public string IdUsuario { get; set; }
        public string Matricula { get; set; }
        public string Nombre { get; set; }
        public string Correo { get; set; }
        public decimal Saldo { get; set; }
    }
}
