using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services.Factories;
using CEMS.Web.Data;
using CEMS.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CEMS.Web.Controllers;

[Route("[controller]/[action]")]
    public class AccountController : Controller
{
    private readonly IParticipantRepository _participantRepository;
    private readonly IUserFactory _userFactory;
    private readonly ApplicationDbContext _context;

    public AccountController(IParticipantRepository participantRepository, IUserFactory userFactory, ApplicationDbContext context)
    {
        _participantRepository = participantRepository;
        _userFactory = userFactory;
        _context = context;
    }

    // GET /Account/Login
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // Look up by email across both Admin and Participant
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == model.Email.ToLower());

        if (user is null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return user.Role == UserRole.Admin
            ? Redirect("/admin/events")
            : Redirect("/events");
    }

    // GET /Account/Register
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // POST /Account/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterAccountViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Check email not already taken
        var existing = await _participantRepository.GetByEmailAsync(model.Email);
        if (existing is not null)
        {
            ModelState.AddModelError(string.Empty, "An account with this email already exists.");
            return View(model);
        }

        var participant = (CEMS.Web.Models.Domain.Participant)_userFactory.CreateUser(
            model.FullName,
            model.Email,
            model.Password,
            UserRole.User,
            model.PhoneNumber
        );

        await _participantRepository.AddAsync(participant);

        return RedirectToAction(nameof(Login));
    }

    // POST /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }
}