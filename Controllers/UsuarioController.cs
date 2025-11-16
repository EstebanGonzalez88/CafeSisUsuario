using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Services.Description;
using System.Web.UI;
using UserCafeSis.Models;
using UserCafeSis.ServiceReferenceCS;
using System.Web.Security;

namespace UserCafeSis.Controllers
{
    public class UsuarioController : Controller
    {
        // Proxy del servicio ASMX (ServiceReferenceCS)
        // Lo definimos aquí para reutilizar la instancia en todos los métodos
        private ServiceReferenceCS.WebService1SoapClient servicio = new ServiceReferenceCS.WebService1SoapClient();

        // --- LOGIN ---

        // GET: Usuario/Login
        [HttpGet]
        [AllowAnonymous] // Permite que cualquiera vea la página de Login
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous] // Permite que cualquiera intente hacer login
        public ActionResult Login(string matricula, string contrasena)
        {
            // Validación básica de entrada
            if (string.IsNullOrEmpty(matricula) || string.IsNullOrEmpty(contrasena))
            {
                ViewBag.Mensaje = "⚠️ Matrícula y contraseña son requeridas.";
                return View();
            }

            try
            {
                var userData = servicio.IniciarSesion(matricula, contrasena);

                if (userData != null)
                {
                    // 1. Guardamos los datos del usuario en la sesión
                    var usuario = new UsuarioModel
                    {
                        Matricula = userData.Matricula,
                        Nombre = userData.Nombre,
                        Correo = userData.Correo,
                        Saldo = userData.Saldo
                    };
                    Session["UsuarioActual"] = usuario;

                    // 2. ¡AQUÍ ESTÁ LA SOLUCIÓN!
                    // Creamos la cookie de autenticación que "recuerda" al usuario.
                    FormsAuthentication.SetAuthCookie(usuario.Matricula, false); // false = no recordar si cierra el navegador

                    // 3. Redirigimos a la página de Inicio
                    return RedirectToAction("Inicio");
                }
                else
                {
                    ViewBag.Mensaje = "⚠️ Matrícula o contraseña incorrecta.";
                    return View();
                }
            }
            catch (Exception ex)
            {
                // Opcional: Registrar el error 'ex' en un log.
                // No es buena idea mostrar ex.Message directamente al usuario.
                ViewBag.Mensaje = "❌ Ocurrió un error inesperado al iniciar sesión.";
                return View();
            }
        }

        // --- LOGOUT (CERRAR SESIÓN) ---

        // GET: Usuario/Logout
        public ActionResult Logout()
        {
            // 1. Borra la cookie de autenticación
            FormsAuthentication.SignOut();

            // 2. Limpia y abandona la sesión
            Session.Clear();
            Session.Abandon();

            // 3. Manda al usuario al Login
            return RedirectToAction("Login", "Usuario");
        }

        // --- PÁGINAS PROTEGIDAS ---

        // GET: Usuario/Inicio
        [Authorize] // ¡PROTECCIÓN! Solo usuarios con cookie pueden entrar.
        public ActionResult Inicio()
        {
            // Ya no necesitas 'if (usuario == null) return RedirectToAction("Login");'
            // El atributo [Authorize] lo hace automáticamente por nosotros.

            var usuario = Session["UsuarioActual"] as UsuarioModel;

            // Caso borde: Si la cookie existe pero la sesión se perdió (ej. reinicio de servidor)
            if (usuario == null)
            {
                // Forzamos un logout completo para que inicie sesión de nuevo y recree la sesión
                return RedirectToAction("Logout");
            }

            try
            {
                // Refrescamos los datos (como lo tenías) por si cambiaron desde el WPF
                var userData = servicio.ObtenerUsuarioPorMatricula(usuario.Matricula);
                if (userData != null)
                {
                    usuario.Nombre = userData.Nombre;
                    usuario.Correo = userData.Correo;
                    usuario.Saldo = userData.Saldo;
                    Session["UsuarioActual"] = usuario; // Actualizamos la sesión
                }
            }
            catch (Exception ex)
            {
                ViewBag.Mensaje = "Error al refrescar datos: " + ex.Message;
            }

            return View(usuario);
        }

        // En UsuarioController.cs

        [Authorize] // Protege la acción
        public ActionResult Historial()
        {
            // Usamos el mismo patrón de validación que establecimos
            var usuario = Session["UsuarioActual"] as UsuarioModel;
            if (usuario == null) return RedirectToAction("Logout");

            try
            {
                // 1. Llamada al servicio web ASMX
                // Nota: transaccionesServicio será un array de ServiceReferenceCS.Transaccion
                var transaccionesServicio = servicio.VerHistorialCompras(usuario.Matricula);

                // Hacemos el casting explícito que resuelve el error CS1660
                var transaccionesArray = transaccionesServicio as ServiceReferenceCS.Transaccion[];

                if (transaccionesArray == null)
                {
                    ViewBag.Mensaje = "Error: Formato de datos no válido desde el servidor.";
                    return View(new List<TransaccionModel>());
                }

                // 2. Usamos LINQ Select para mapear el array del servicio a tu modelo local.
                var list = transaccionesArray.Select(t => new TransaccionModel
                {
                    TransaccionID = t.VentaID,
                    //Producto = t.Producto,
                    Total = t.Total,
                    Fecha = t.Fecha
                }).ToList();

                // 3. Devolver la lista a la vista
                if (list.Count == 0)
                {
                    ViewBag.Mensaje = "No se encontraron compras en tu historial.";
                }

                return View(list);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "❌ Error al cargar historial: " + ex.Message;
                // Devuelve una lista vacía en caso de excepción para evitar errores en la vista.
                return View(new List<TransaccionModel>());
            }
        }




        // --- SECCIÓN DE RECARGAS ---

        // GET: Usuario/Recargar (Formulario para recargar)
        [Authorize] // ¡PROTECCIÓN!
        public ActionResult Recargar()
        {
            // Corregí la clave de sesión, usabas "Usuario" en lugar de "UsuarioActual"
            var usuario = Session["UsuarioActual"] as UsuarioModel;
            if (usuario == null) return RedirectToAction("Logout"); // Sesión perdida

            return View(usuario);
        }

        // POST: Usuario/Recargar (Acción que procesa la recarga)
        [HttpPost]
        [Authorize] // ¡PROTECCIÓN!
        public ActionResult Recargar(decimal monto, string metodo)
        {
            // Corregí la clave de sesión
            var usuario = Session["UsuarioActual"] as UsuarioModel;
            if (usuario == null) return RedirectToAction("Logout"); // Sesión perdida

            try
            {
                // Usamos la instancia 'servicio' de la clase, no creamos una nueva
                string resultado = servicio.RecargarSaldo(usuario.Matricula, monto, metodo);

                // Refrescar saldo desde la BD
                var actualizado = servicio.ObtenerUsuarioPorMatricula(usuario.Matricula);
                if (actualizado != null)
                {
                    usuario.Saldo = actualizado.Saldo;
                    Session["UsuarioActual"] = usuario; // Actualizar sesión
                }

                ViewBag.Mensaje = resultado;
                return View(usuario); // Devuelve la vista con el usuario actualizado
            }
            catch (Exception ex)
            {
                ViewBag.Mensaje = "❌ Error al recargar: " + ex.Message;
                return View(usuario); // Devuelve la vista con el usuario (antes de recargar)
            }
        }

        // GET: Usuario/Recargas (Historial de recargas)
        [Authorize] // ¡PROTECCIÓN!
        public ActionResult Recargas()
        {
            // Corregí la clave de sesión
            var usuario = Session["UsuarioActual"] as UsuarioModel;
            if (usuario == null) return RedirectToAction("Logout"); // Sesión perdida

            try
            {
                // Usamos la instancia 'servicio' de la clase
                var recargas = servicio.VerHistorialRecargas(usuario.Matricula);

                // Asumo que tu vista espera una Lista (como en tu código original)
                return View(recargas.ToList());
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Error al cargar recargas: " + ex.Message;
                // Corregí el tipo de lista para que coincida con tu código original
                return View(new List<ServiceReferenceCS.Recarga>());
            }
        }
    }
}