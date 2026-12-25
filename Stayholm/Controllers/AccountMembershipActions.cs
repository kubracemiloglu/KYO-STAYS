using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Services.Abstract;
using System.Globalization;
namespace Stayholm.Controllers;
public partial class AccountController
{
    private void TokenHeaders(){Response.Headers["Referrer-Policy"]="no-referrer";Response.Headers.CacheControl="no-store";}
    [AllowAnonymous,HttpGet]public IActionResult Register()=>View(new RegisterDto());
    [AllowAnonymous,HttpPost,EnableRateLimiting("account")]
    public async Task<IActionResult> Register(RegisterDto model,[FromServices] IMembershipService membership)
    {
        if(!ModelState.IsValid)return View(model);
        await membership.RegisterAsync(model,CultureInfo.CurrentUICulture.Name);return View("AccountNotice","RegistrationReceived");
    }
    [AllowAnonymous,HttpGet]public IActionResult ForgotPassword()=>View("EmailRequest",new EmailRequestDto());
    [AllowAnonymous,HttpPost,EnableRateLimiting("account")]
    public async Task<IActionResult> ForgotPassword(EmailRequestDto model,[FromServices] IMembershipService membership)
    {
        if(!ModelState.IsValid)return View("EmailRequest",model);
        await membership.RequestTokenAsync(model.Email,"reset",CultureInfo.CurrentUICulture.Name);return View("AccountNotice","EmailRequestRecorded");
    }
    [AllowAnonymous,HttpGet]public IActionResult ResendVerification()=>View("EmailRequest",new EmailRequestDto());
    [AllowAnonymous,HttpPost,EnableRateLimiting("account")]
    public async Task<IActionResult> ResendVerification(EmailRequestDto model,[FromServices] IMembershipService membership)
    {
        if(!ModelState.IsValid)return View("EmailRequest",model);
        await membership.RequestTokenAsync(model.Email,"verify",CultureInfo.CurrentUICulture.Name);return View("AccountNotice","EmailRequestRecorded");
    }
    [AllowAnonymous,HttpGet]public IActionResult ConfirmEmail(string userId,string token){TokenHeaders();return View("ConfirmToken",new TokenDto{UserId=userId,Token=token});}
    [AllowAnonymous,HttpPost,EnableRateLimiting("account")]
    public async Task<IActionResult> ConfirmEmail(TokenDto model,[FromServices] IMembershipService membership)
    {
        TokenHeaders();if(!ModelState.IsValid)return View("ConfirmToken",model);
        await membership.ConfirmAsync(model,"verify");return View("AccountNotice","EmailVerified");
    }
    [AllowAnonymous,HttpGet]public IActionResult ConfirmEmailChange(string userId,string token){TokenHeaders();return View("ConfirmToken",new TokenDto{UserId=userId,Token=token});}
    [AllowAnonymous,HttpPost,EnableRateLimiting("account")]
    public async Task<IActionResult> ConfirmEmailChange(TokenDto model,[FromServices] IMembershipService membership)
    {
        TokenHeaders();if(!ModelState.IsValid)return View("ConfirmToken",model);
        await membership.ConfirmAsync(model,"emailchange");await HttpContext.SignOutAsync();return View("AccountNotice","EmailChanged");
    }
    [AllowAnonymous,HttpGet]public IActionResult ResetPassword(string userId,string token){TokenHeaders();return View(new ResetPasswordDto{UserId=userId,Token=token});}
    [AllowAnonymous,HttpPost,EnableRateLimiting("account")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto model,[FromServices] IMembershipService membership)
    {
        TokenHeaders();if(!ModelState.IsValid)return View(model);
        await membership.ResetPasswordAsync(model);await HttpContext.SignOutAsync();return View("AccountNotice","PasswordResetDone");
    }
}

