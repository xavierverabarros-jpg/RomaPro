using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Web.Areas.Core.Controllers;

[Area("Core")]
public class AccountController(
    SignInManager<ApplicationUser> signIn,
    UserManager<ApplicationUser> users,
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
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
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

        var resultado = await signIn.PasswordSignInAsync(usuario, password,
            isPersistent: false, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            logger.LogInformation("Login exitoso: {Usuario} desde {Ip}", usuario.Email, HttpContext.Connection.RemoteIpAddress);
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
