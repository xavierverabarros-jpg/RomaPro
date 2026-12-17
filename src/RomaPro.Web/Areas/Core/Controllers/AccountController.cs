using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Domain.Entities.Notificaciones;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Web.Areas.Core.Controllers;

[Area("Core")]
public class AccountController(
    SignInManager<ApplicationUser> signIn,
    UserManager<ApplicationUser> users,
    AppDbContext db,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string email, string password, bool recuerdame = false, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        // Anti-enumeración: mensaje genérico para email inexistente y contraseña errónea
        var mensaje = "Credenciales inválidas.";

        var usuario = await users.FindByEmailAsync(email);
        if (usuario is null)
        {
            logger.LogWarning("Login fallido (usuario inexistente): {Ip}", HttpContext.Connection.RemoteIpAddress);
            ModelState.AddModelError(string.Empty, mensaje);
            return View();
        }

        if (!usuario.Activo)
        {
            logger.LogWarning("Login de usuario desactivado: {Usuario}", usuario.Email);
            ModelState.AddModelError(string.Empty, mensaje);
            return View();
        }

        // Siempre sesión no persistente; si el usuario marcó "Recordarme" re-emitimos
        // el ticket con 7 días (una única cookie en la respuesta, sin doble ticket).
        var resultado = await signIn.PasswordSignInAsync(usuario, password,
            isPersistent: false, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            logger.LogInformation("Login exitoso: {Usuario} desde {Ip} (persistente: {Persistente})",
                usuario.Email, HttpContext.Connection.RemoteIpAddress, recuerdame);

            if (recuerdame)
            {
                // Re-emitir el ticket con vida de 7 días: sin la casilla queda cookie de
                // sesión (muere al cerrar el navegador); con ella, persistente una semana.
                var principal = await signIn.CreateUserPrincipalAsync(usuario);
                await HttpContext.SignInAsync(IdentityConstants.ApplicationScheme, principal,
                    new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                    });
            }

            // Anti open-redirect: solo URLs locales
            return LocalRedirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);
        }
        if (resultado.IsLockedOut)
        {
            logger.LogWarning("Cuenta bloqueada por intentos fallidos: {Usuario}", usuario.Email);
            // Anti-enumeración: mismo mensaje genérico — el lockout no confirma existencia de cuenta
            ModelState.AddModelError(string.Empty, mensaje);
            return View();
        }

        ModelState.AddModelError(string.Empty, mensaje);
        return View();
    }

    // ─── Recuperación de contraseña ────────────────────────────────────────────
    // Anti-enumeración: la respuesta es idéntica exista o no el email. El token
    // se envía por el motor de email (outbox) solo si hay SMTP configurado.

    [HttpGet]
    [AllowAnonymous]
    public IActionResult OlvidoPassword() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> OlvidoPassword(string email)
    {
        var usuario = await users.FindByEmailAsync(email);

        if (usuario is { Activo: true } && !string.IsNullOrEmpty(usuario.Email))
        {
            var token = await users.GeneratePasswordResetTokenAsync(usuario);
            var url = Url.Action(nameof(ResetPassword), "Account",
                new { area = "Core", codigo = token }, protocol: HttpContext.Request.Scheme);

            var cuerpo = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#212529;">
                  <div style="border-bottom:2px solid #1f4e79;padding-bottom:8px;margin-bottom:16px;">
                    <span style="font-size:18px;font-weight:600;">RomaPro</span>
                    <span style="color:#6c757d;font-size:13px;"> — Plataforma administrativa</span>
                  </div>
                  <h2 style="font-size:16px;margin:0 0 8px;">Recuperar contraseña</h2>
                  <p style="font-size:14px;line-height:1.5;">Se solicitó restablecer la contraseña de tu cuenta
                     ({System.Net.WebUtility.HtmlEncode(usuario.Email)}). Si no fuiste tú, ignora este correo;
                     tu contraseña sigue vigente.</p>
                  <p style="margin-top:16px;">
                    <a href="{url}" style="background:#1f4e79;color:#ffffff;padding:8px 16px;text-decoration:none;border-radius:6px;display:inline-block;">Restablecer contraseña</a>
                  </p>
                  <p style="font-size:12px;color:#6c757d;margin-top:24px;">El enlace es válido por 24 horas.
                    Si el botón no funciona, copia esta dirección en tu navegador:<br />
                    <span style="word-break:break-all;">{url}</span></p>
                </div>
                """;

            // Outbox: el worker lo envía (o queda en bandeja interna si no hay SMTP)
            db.EnviosEmail.Add(new EnvioEmail
            {
                DestinatarioEmail = usuario.Email,
                DestinatarioNombre = usuario.NombreCompleto,
                Asunto = "RomaPro: recuperar contraseña",
                Cuerpo = cuerpo,
                Estado = EstadoEnvioEmail.EnColado,
                ProximoIntento = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            logger.LogInformation("Solicitud de reset de contraseña encolada para {Usuario}", usuario.Email);
        }
        else
        {
            logger.LogWarning("Solicitud de reset para email inexistente/inactivo: {Ip}", HttpContext.Connection.RemoteIpAddress);
        }

        // Idéntico exista o no la cuenta (anti-enumeración)
        TempData["Ok"] = "Si el correo corresponde a una cuenta activa, te enviamos un enlace para restablecer la contraseña. Revisa también la carpeta de spam.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? codigo = null)
    {
        if (string.IsNullOrEmpty(codigo))
        {
            TempData["Error"] = "El enlace de recuperación no es válido. Solicita uno nuevo.";
            return RedirectToAction(nameof(OlvidoPassword));
        }
        return View(new ResetPasswordInput(codigo, "", "", ""));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ResetPassword(ResetPasswordInput input)
    {
        if (!ModelState.IsValid) return View(input);

        var usuario = await users.FindByEmailAsync(input.Email);
        if (usuario is null)
        {
            // Token/email inválidos: mismo mensaje sin revelar cuál falló
            ModelState.AddModelError(string.Empty, "El enlace no es válido o expiró. Solicita uno nuevo.");
            return View(input);
        }

        var resultado = await users.ResetPasswordAsync(usuario, input.Codigo, input.Password);
        if (resultado.Succeeded)
        {
            // Refrescar el security stamp invalida las sesiones previas (incluye recuerdame)
            await users.UpdateSecurityStampAsync(usuario);
            logger.LogInformation("Contraseña restablecida: {Usuario}", usuario.Email);
            TempData["Ok"] = "Tu contraseña fue actualizada. Inicia sesión con la nueva.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var e in resultado.Errors)
        {
            var desc = e.Code == "InvalidToken"
                ? "El enlace no es válido o expiró. Solicita uno nuevo."
                : e.Description;
            ModelState.AddModelError(string.Empty, desc);
        }
        return View(input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccesoDenegado() => View();
}

/// <summary>Input del formulario de restablecimiento.</summary>
public record ResetPasswordInput(string Codigo, string Email, string Password, string ConfirmarPassword)
{
    public ResetPasswordInput() : this("", "", "", "") { }
}
