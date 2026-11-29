# FleetDrive security review (#56)

**Scope:** `muhamedmujanovicb/RentACarPortal` at Commit 38 (`20a2585`), the same code as your local `RentACarPortal-recovered` folder. I also searched the full git history, because the repository is public.
**Mode:** report only. No files were changed.
**Reviewed:** `Program.cs`, every controller, every service, the models, `AppDbContext`, the appsettings files, every view, and the git history (69 commits).

---

## Summary

| # | Severity | Finding | Where |
|---|---|---|---|
| H1 | **High** | Reset and verification links are built from the request's Host header, so an attacker can make your Gmail send a real reset email that points to their own site | `PasswordResetController.cs:38`, `VerificationController.cs:76`, `SignUpController.cs:93`, `appsettings.json:8` |
| H2 | **High\*** | The public git history contains `fleetdrive.db`, with plaintext passwords and passport/ID numbers | commits `fbdc484` … `d1fa0e5` |
| H3 | **High** | Login has no brute-force protection, and company usernames are listed publicly | `LoginController.cs:28` |
| M1 | Medium | A password reset (or logout) doesn't end existing sessions | `Program.cs:29-50`, `PasswordResetController.cs:124-139` |
| M2 | Medium | No per-IP rate limit on signup, resend or forgot-password, so anyone can email-bomb people and burn your Gmail sending quota | `SignUpController.cs:32`, `VerificationController.cs:68`, `PasswordResetController.cs:30` |
| M3 | Medium | Signup reveals which emails are registered | `SignUpController.cs:58-63` |
| M4 | Medium | Emails are sent inline, so response time reveals whether an account exists | `PasswordResetController.cs:46,55`, `VerificationController.cs:84,93` |
| M5 | Medium | Booking requests are silently deleted after 10 minutes, and there's no cap on pending requests | `BookingManager.cs:24`, `DashboardService.cs:40-69` |
| M6 | Medium | Signup has no password rules | `SignUpController.cs:67` |
| L1 | Low | Simultaneous signups cause a 500, and the same email can end up in both tables | `SignUpController.cs:49-63,91`, `AppDbContext.cs:25-28` |
| L2 | Low | The verification link is a GET that changes state, so email scanners can verify accounts | `VerificationController.cs:20-59` |
| L3 | Low | Unverified accounts never expire, so emails and usernames can be squatted | `SignUpController.cs:58` |
| L4 | Low | Usernames have no rules, and the company lookup is case-insensitive, so companies can be impersonated | `SignUpController.cs:32-49`, `FleetService.cs:30` |
| L5 | Low | CDN scripts have no integrity check, chart.js is unpinned, and the reset page has no referrer policy | `Statistics.cshtml:141`, `ResetPasswordForm.cshtml:11-15` |
| L6 | Low | A missing password field causes a 500, and every launch profile runs as Development | `PasswordService.cs:15-27`, `launchSettings.json` |
| L7 | Low (bug) | Broken and hard-coded links | `SignUpForm.cshtml:100`, `UserDashboard.cshtml:92`, `LoginForm.cshtml:99` |

\*H2 is High if any of that data is real, and Low if it's all made-up test data. Only you can tell.

---

## Checklist status

✅ handled correctly · ❌ finding below · ⚠️ partly

| Checklist item | Status | Notes |
|---|---|---|
| Verification tokens: randomness | ✅ | 32 bytes from `RandomNumberGenerator`, which is a cryptographic generator (`TokenService.cs:12`) |
| Verification tokens: hashing | ✅ | Only the SHA-256 hash is stored (`TokenService.cs:19`). A plain SHA-256 without salt is correct here, because the token itself is random and long. |
| Verification tokens: 24-hour expiry | ✅ | `SignUpController.cs:72`, `VerificationController.cs:75`. The lookup checks `ExpiresAt > now`. |
| Verification tokens: cleared after use | ✅ | `VerificationController.cs:37-38` and `50-51` null both the hash and the expiry, so a link works once. A resend replaces the old token. |
| Cookie vs database (stale cookie) | ✅ | `Program.cs:29-50` re-checks the Id and `IsEmailVerified` on every request, then rejects and signs out. A deleted account fails because a new account gets a new Id. This doesn't cover a password change (M1). |
| User enumeration: password reset | ⚠️ | The message is identical for every email ✅. The response time is not (M4). |
| User enumeration: resend verification | ⚠️ | Same message ✅, and the same timing leak (M4) |
| User enumeration: login | ✅ | The "please verify" message appears only after a correct password, so it reveals nothing to an attacker. (There's a small timing difference, covered under M4.) |
| User enumeration: signup | ❌ | M3 |
| Simultaneous signups | ⚠️ | The unique indexes do protect the data ✅. The user gets a 500, and nothing stops the same email being used in both tables (L1). |
| Login gate for unverified accounts | ✅ | `LoginController.cs:36,50`, and enforced again on every request in `Program.cs` |
| Resend: rate limiting | ⚠️ | 5-minute cooldown per account ✅ (`VerificationController.cs:100-103`). No per-IP limit (M2). |
| Email content: username HTML-encoded | ✅ | Every piece of user text in all six emails goes through `WebUtility.HtmlEncode`. Passport and ID numbers are never emailed ✅. |
| Email content: link built safely | ❌ | H1 |
| Verification link is a state-changing GET | ❌ | L2. (The reset link is done right: its GET only shows the form.) |
| Password reset: token reuse and expiry | ✅ | Random, hashed, 1 hour, cleared on use (`PasswordResetController.cs:129-130,135-136`), verified accounts only, 5-minute cooldown, 8–128 characters |
| Password reset: sessions invalidated | ❌ | M1 |
| Secrets: app password in user-secrets | ✅ | Read only from configuration (`GmailEmailSender.cs:14-17`). I searched every commit, and no app password or `secrets.json` was ever committed. |
| Secrets: database out of git | ⚠️ | Ignored and untracked now ✅ (`.gitignore:366-368`). Still present in the history of a public repo (H2). |
| Per-IP rate limiting | ❌ | M2. There's no `AddRateLimiter` anywhere. |
| Sonnet: expired requests deleted silently | ❌ | M5. It's worse than described, because the hold is only 10 minutes. |
| Sonnet: host-built links | ❌ | H1 |
| Sonnet: sessions survive a reset | ❌ | M1 |
| Sonnet: signup has no password rules | ❌ | M6 |
| Sonnet: no per-IP limit on forgot-password | ❌ | M2 |
| Sonnet: inline email sending | ❌ | M4 |
| Sonnet: hard-coded Sign up / Log in links | ❌ | L7. The "Log in" link really is broken. |

---

## Findings

### H1 · High · Reset links are built from the Host header

**Where:** `PasswordResetController.cs:38`, `VerificationController.cs:76`, `SignUpController.cs:93`, `appsettings.json:8` (`"AllowedHosts": "*"`)

**What an attacker does:**
1. They open `/PasswordReset/ForgotPasswordForm` once to get an antiforgery token and its cookie.
2. They send the POST with a script, setting the victim's email and the header `Host: fleetdrive-login.com`, a domain they own. Antiforgery doesn't check the Host header, so the request is accepted.
3. `Url.Action(..., Request.Scheme)` builds `https://fleetdrive-login.com/PasswordReset/ResetPasswordForm?token=REAL_TOKEN`.
4. Your real Gmail account sends that link to the victim. It's a genuine email from your address and it passes spam checks.
5. The victim clicks it. The attacker's server logs the token, then redirects to your real site so nothing looks wrong.
6. The attacker opens the real reset page with that token and sets a new password. The account is theirs.

The verification link has the same flaw, with less impact.

**The concept:** when you pass a scheme to `Url.Action`, it builds an absolute URL using whatever the client put in the `Host` header. With `AllowedHosts: "*"`, ASP.NET Core accepts any host. Never build a link that goes into an email from the incoming request. Use a base URL that you configure.

**Fix:**

`appsettings.json`
```json
// Before
"AllowedHosts": "*",

// After
"AllowedHosts": "localhost;fleetdrive.example.com",
"App": {
  "PublicBaseUrl": "https://localhost:7288"
}
```

New `Services/LinkBuilder.cs`, registered in `Program.cs` with `builder.Services.AddSingleton<LinkBuilder>();`
```csharp
public class LinkBuilder
{
    private readonly string _baseUrl;

    public LinkBuilder(IConfiguration config)
    {
        _baseUrl = (config["App:PublicBaseUrl"]
            ?? throw new InvalidOperationException("App:PublicBaseUrl is not configured.")).TrimEnd('/');
    }

    public string WithToken(string path, string token) =>
        $"{_baseUrl}{path}?token={Uri.EscapeDataString(token)}";
}
```

In the three controllers:
```csharp
// Before
var link = Url.Action("ResetPasswordForm", "PasswordReset", new { token }, Request.Scheme)!;

// After
var link = _links.WithToken("/PasswordReset/ResetPasswordForm", token);
```

`NotificationManager.cs:33` and `:101`, as defense in depth:
```csharp
// Before
<p><a href=""{resetLink}"">Reset my password</a></p>

// After
<p><a href=""{WebUtility.HtmlEncode(resetLink)}"">Reset my password</a></p>
```

Either change alone stops the attack. Do both: the base URL protects the links, and `AllowedHosts` rejects bad hosts everywhere.

---

### H2 · High\* · Public git history contains the database

**Where:** `RentACarPortal/fleetdrive.db` (plus `-wal` and `-shm`) was committed 19 times, from `fbdc484` (commit 7.1) up to `d1fa0e5` (Commit 34). It was removed in `969a38b` (Commit 35). Passwords were only hashed from `7a8d50a` (Commit 28) on.

**What I found:** I counted rows and checked formats without printing any values.
- In the last committed copy (`d1fa0e5`), 2 of 8 accounts still store their password in plain text, and all 5 contracts have passport and/or personal ID numbers filled in.
- In older copies (for example `c30e343`), every password is plain text.

**What an attacker does:** they clone the public repo, run `git checkout d1fa0e5 -- RentACarPortal/fleetdrive.db`, and open the file in any SQLite browser. That gives them usernames, plaintext passwords and identity-document numbers. If anyone reused one of those passwords elsewhere (Gmail, GitHub), that account is at risk.

**The concept:** deleting a file in a new commit doesn't remove it from history. Every older commit still contains it, and on a public repo anyone can read it.

**Fix:** if all of it is fake test data, write that down and move on (Low). If anything is real:
1. Change any real password that appears there, everywhere it was used.
2. Rewrite history and force-push:
   ```bash
   pip install git-filter-repo
   git filter-repo --invert-paths \
     --path RentACarPortal/fleetdrive.db \
     --path RentACarPortal/fleetdrive.db-wal \
     --path RentACarPortal/fleetdrive.db-shm
   git push --force --all
   ```
3. Existing clones and forks keep the old data, and GitHub may still serve old commits by hash until it runs garbage collection. You can ask GitHub Support to purge cached views. If the passport/ID numbers are real people's, rotating isn't possible, so treat them as exposed.

---

### H3 · High · No brute-force protection on login

**Where:** `LoginController.cs:28-62`, together with M6 (no password rules)

**What an attacker does:** every company username is shown to every logged-in client on the Booking Companies page (`BookingCompanies.cshtml:86`). An attacker signs up as a client, copies the company names, and runs a script that tries the 10,000 most common passwords against each one. Nothing slows them down or locks the account. Signup accepts passwords like `1` or `123456`, so some company account will fall. A company account exposes its clients' passport numbers, ID numbers and addresses.

A side effect: each attempt runs PBKDF2 with 100,000 iterations, so a flood of login requests is also a cheap way to max out your CPU.

**The concept:** a login form is a guessing machine unless you limit the guesses. Use two layers. A per-IP limit stops one machine from hammering. A per-account lockout stops a botnet that spreads across many IPs from targeting one account.

**Fix:**

Layer 1 is the per-IP limiter. It's built into .NET 8, so there's no package to install. In `Program.cs`:
```csharp
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));

    options.AddPolicy("email", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));
});

// pipeline: Before
app.UseRouting();
app.UseAuthentication();

// pipeline: After (UseRateLimiter must come after UseRouting so it can see the attributes)
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
```
```csharp
// LoginController: Before
[HttpPost]
public async Task<IActionResult> ProcessLogin(string username, string password)

// After
[HttpPost]
[EnableRateLimiting("login")]
public async Task<IActionResult> ProcessLogin(string username, string password)
```
If you ever deploy behind a reverse proxy, also set up `UseForwardedHeaders`. Otherwise every user shares the proxy's IP and lands in one bucket.

Layer 2 is a per-account lockout. Add `int FailedLoginCount` and `DateTime? LockoutEndsAt` to `Client` and `Company` (this needs a migration). Then in the login check:
```csharp
// After (company branch; the client branch is the same)
if (matchingCompany != null)
{
    if (matchingCompany.LockoutEndsAt > DateTime.UtcNow)
    {
        ViewBag.ErrorMessage = "Invalid username or password";   // same text, so the lockout isn't revealed
        return View("LoginForm");
    }

    if (_passwords.Verify(matchingCompany.Password, password))
    {
        matchingCompany.FailedLoginCount = 0;
        _context.SaveChanges();
        // ...verified check + SignInUser as today
    }
    else
    {
        matchingCompany.FailedLoginCount++;
        if (matchingCompany.FailedLoginCount >= 5)
        {
            matchingCompany.LockoutEndsAt = DateTime.UtcNow.AddMinutes(15);
            matchingCompany.FailedLoginCount = 0;
        }
        _context.SaveChanges();
    }
}
```
Keep the lockout short, around 15 minutes. A long lockout would let anyone lock a company out on purpose.

---

### M1 · Medium · Sessions survive a password reset and a logout

**Where:** `Program.cs:29-50` checks only the Id and the verified flag. `PasswordResetController.cs:124-139` changes the password and does nothing else.

**What happens:** someone logs in on a library PC and forgets to log out, or their cookie gets stolen. They notice and reset their password. The other session stays valid for up to 8 hours, because nothing in the cookie depends on the password. Logout has the same gap: it deletes the cookie in your browser, but a copy of that cookie still works.

**The concept:** a cookie proves "the server signed this", not "this person still has access". To revoke cookies, store a random **security stamp** on the account, put it in the cookie, and compare it on every request. Changing the stamp instantly invalidates every cookie issued before the change. ASP.NET Identity uses the same idea.

**Fix:**

Model (`Client` and `Company`, plus a migration):
```csharp
public string SecurityStamp { get; set; } = Guid.NewGuid().ToString();
```
`LoginController.SignInUser`. Pass the stamp in and add it as a claim:
```csharp
// Before
new Claim(ClaimTypes.Role, role)

// After
new Claim(ClaimTypes.Role, role),
new Claim("stamp", securityStamp)
```
`Program.cs` `OnValidatePrincipal`:
```csharp
// Before
valid = await db.Companies.AnyAsync(c => c.Id == id && c.IsEmailVerified);

// After
var stamp = context.Principal?.FindFirst("stamp")?.Value;
valid = await db.Companies.AnyAsync(c => c.Id == id && c.IsEmailVerified && c.SecurityStamp == stamp);
// same for Clients
```
`PasswordResetController.ResetPassword`:
```csharp
// After, next to the password change
company.SecurityStamp = Guid.NewGuid().ToString();
```
Old cookies don't have the claim, so everyone has to log in once after you deploy this. You can also rotate the stamp on logout, which logs that user out on every device.

---

### M2 · Medium · No per-IP limit on the endpoints that send email

**Where:** `SignUpController.ProcessSignUp`, `VerificationController.ResendVerification`, `PasswordResetController.ForgotPassword`. Only a per-account cooldown exists.

**What an attacker does:** they script 1,000 signups using 1,000 other people's email addresses, and each person gets a "verify" email from you. Then they hit Resend for each address every 5 minutes, which the per-account cooldown allows. Gmail caps how much a personal account can send per day. Once you hit the cap, your real password-reset and booking emails start failing. `TrySendAsync` only logs the failure, so nobody notices. Gmail may also flag or suspend the account for spam.

**The concept:** a per-account cooldown protects each inbox. A per-IP limit protects *your* sending capacity. You need both.

**Fix:** use the `"email"` policy from H3:
```csharp
// Before
[HttpPost]
public async Task<IActionResult> ForgotPassword(string email)

// After
[HttpPost]
[EnableRateLimiting("email")]
public async Task<IActionResult> ForgotPassword(string email)
```
Add the same attribute to `ProcessSignUp` and `ResendVerification`.

---

### M3 · Medium · Signup reveals registered emails

**Where:** `SignUpController.cs:58-63`

**What an attacker does:** they type `someone@example.com` into signup and read "That email is already registered." Now they know that person uses FleetDrive and can target them with phishing ("Your FleetDrive booking…"). This undoes the careful same-message design you built into the forgot-password form in #55.

**The concept:** every form that takes an email should give the same visible answer whether or not the account exists. The real owner learns the truth by email instead, because only they can read it.

**Fix:**
```csharp
// Before
if (emailTaken)
{
    ViewBag.ErrorMessage = "That email is already registered.";
    return View("SignUpForm");
}

// After
if (emailTaken)
{
    // "Someone tried to create a FleetDrive account with this address.
    //  If it was you, log in or use Forgot password."
    await _notifications.SendAlreadyRegisteredEmailAsync(email);
    TempData["LoginInfo"] = "Account created. Check your email and click the link to verify before logging in.";
    return RedirectToAction("LoginForm", "Login");
}
```
Put this new email behind the same per-IP limit (M2), and do it together with M4, otherwise the timing still gives it away. The "username taken" message can stay. Usernames are public in this app anyway, and an attacker can't use them to learn emails.

---

### M4 · Medium · Inline email sending leaks timing

**Where:** `PasswordResetController.cs:46,55`, `VerificationController.cs:84,93`, `SignUpController.cs:94`

**What an attacker does:** they submit forgot-password for 500 addresses and time each response. A real account means an SMTP connect, a TLS handshake, a login and a send before the redirect, roughly 1–3 seconds. An unknown address answers in a few milliseconds. The identical message doesn't help when the timing differs that much.

Login has a smaller version of this. An unknown username skips password hashing entirely (`LoginController.cs:34,48`), so it answers about 100 ms faster.

**The concept:** a response must take the same time whether or not the account exists. The cleanest way is to never do the slow part during the request. Put the email in a queue and let a background worker send it.

**Fix:**
```csharp
// New: Services/EmailQueue.cs
public record OutgoingEmail(string To, string Subject, string Body);

public class EmailQueue
{
    private readonly Channel<OutgoingEmail> _channel = Channel.CreateBounded<OutgoingEmail>(500);
    public bool TryEnqueue(OutgoingEmail email) => _channel.Writer.TryWrite(email);
    public IAsyncEnumerable<OutgoingEmail> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

public class EmailBackgroundSender : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly ILogger<EmailBackgroundSender> _logger;

    public EmailBackgroundSender(EmailQueue queue, IEmailSender sender, ILogger<EmailBackgroundSender> logger)
        => (_queue, _sender, _logger) = (queue, sender, logger);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _queue.ReadAllAsync(stoppingToken))
        {
            try { await _sender.SendAsync(email.To, email.Subject, email.Body); }
            catch (Exception ex) { _logger.LogError(ex, "Failed to send email '{Subject}' to {To}", email.Subject, email.To); }
        }
    }
}
```
```csharp
// NotificationManager: Before
private async Task TrySendAsync(string to, string subject, string body)
{
    try { await _emailSender.SendAsync(to, subject, body); }
    catch (Exception ex) { _logger.LogError(...); }
}

// After
private Task TrySendAsync(string to, string subject, string body)
{
    if (!_queue.TryEnqueue(new OutgoingEmail(to, subject, body)))
        _logger.LogError("Email queue full, dropped '{Subject}' to {To}", subject, to);
    return Task.CompletedTask;
}
```
```csharp
// Program.cs: Before
builder.Services.AddScoped<IEmailSender, GmailEmailSender>();

// After (GmailEmailSender only needs IConfiguration, so it's safe as a singleton)
builder.Services.AddSingleton<IEmailSender, GmailEmailSender>();
builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddHostedService<EmailBackgroundSender>();
```
For login, hash against a dummy when the username isn't found, so both paths take the same time:
```csharp
private const string DummyHash = "AQAAAAIAAYagAAAAE..."; // generate once with _passwords.Hash("dummy") and paste it here
// when neither a company nor a client matched:
_passwords.Verify(DummyHash, password ?? "");
```
The trade-off: emails still in the queue are lost if the app restarts. That's acceptable for this app.

---

### M5 · Medium · Booking requests silently deleted, no cap on requests

**Where:** `BookingManager.cs:24` (`HoldExpiresAt = DateTime.Now.AddMinutes(10)`), `DashboardService.cs:40-69`

**What happens (the bug):** a client books at 10:00 and gets "You will get another email when the company answers." The company opens its dashboard at 10:30. The hold expired at 10:10, so `GetPendingContractsAndProcessExpirations` deletes the request before the company ever sees it. No email goes out. In practice, a company only sees requests made in the last 10 minutes before it opens the dashboard. On top of that, if the company opens the request straight from the "new request" email, `AcceptContractRequest` doesn't check the hold, so an "expired" request can still be accepted. The behaviour depends on which page the company opens first.

**What an attacker does (the abuse):** a client scripts a request for every available vehicle of every company. Each vehicle stays `Pending` until that company opens its dashboard, so nobody else can book it. Each request also emails the company. The attacker repeats this whenever vehicles free up, which locks the whole fleet and floods the companies' inboxes.

**The concept:** a hold is a promise to two people, so it should be long enough to keep, and both people should hear when it ends. Any resource a single user can lock needs a per-user cap.

**Fix:**
```csharp
// BookingManager.ProcessBookingRequest: Before
if (!_context.Clients.Any(c => c.Username == loggedInUser)) return false;
...
vehicle.HoldExpiresAt = DateTime.Now.AddMinutes(10);

// After
var client = _context.Clients.FirstOrDefault(c => c.Username == loggedInUser);
if (client == null) return false;
if (_context.Contracts.Count(c => c.ClientId == client.Id && c.Status == ContractStatus.Pending) >= 3) return false;
...
vehicle.HoldExpiresAt = DateTime.Now.AddHours(48);   // pick a window you can promise in the email
```
```csharp
// DashboardService: Before
var expiredContracts = _context.Contracts
    .Where(c => c.Status == ContractStatus.Pending && expiredRegs.Contains(c.RegisterNumberOfVehicle))
    .ToList();
...
if (expiredContracts.Any()) _context.Contracts.RemoveRange(expiredContracts);

// After: snapshot first (like Decline), delete, return the snapshots so the controller emails them after SaveChanges
var expiredContracts = _context.Contracts
    .Include(c => c.Client)
    .Where(c => c.Status == ContractStatus.Pending && expiredRegs.Contains(c.RegisterNumberOfVehicle))
    .ToList();
expiredEmails = expiredContracts
    .Select(c => BuildEmailData(c, currentUser, "The company did not answer in time."))
    .ToList();
...
if (expiredContracts.Any()) _context.Contracts.RemoveRange(expiredContracts);
```
Then `DashboardController` calls a new `SendRequestExpiredAsync` for each snapshot. Also make `AcceptContractRequest` refuse a request whose hold has expired, so both paths behave the same. The bigger fix, when the algorithm project (#11/#12) comes around, is to stop relying on "the company opened its dashboard" as the cleanup trigger.

---

### M6 · Medium · Signup has no password rules

**Where:** `SignUpController.cs:67`. The password goes straight to `Hash()`, so one-character passwords like `a` are accepted, and a missing field causes a 500 (L6).

**What happens:** users pick `1234`, and combined with H3 those accounts are the first to fall. Reset requires 8–128 characters, so the same account can have a weaker password than the reset form would ever allow.

**The concept:** a password rule should live in one place and be used by every form that sets a password.

**Fix:**
```csharp
// New: Services/PasswordRules.cs
public static class PasswordRules
{
    public const int Min = 8, Max = 128;

    public static string? Validate(string? password) =>
        string.IsNullOrEmpty(password) || password.Length < Min || password.Length > Max
            ? $"Password must be between {Min} and {Max} characters."
            : null;
}
```
```csharp
// SignUpController: Before
var hash = _passwords.Hash(password);

// After
var passwordError = PasswordRules.Validate(password);
if (passwordError != null)
{
    ViewBag.ErrorMessage = passwordError;
    return View("SignUpForm");
}
var hash = _passwords.Hash(password);
```
Use `PasswordRules.Validate` in `ResetPassword` too, in place of its own constants. Add `minlength="8" maxlength="128"` to the signup input so users get instant feedback. The server check stays the real rule.

---

### L1 · Low · Simultaneous signups cause a 500 and allow duplicates across tables

**Where:** `SignUpController.cs:49-63` (check), `:91` (save), `AppDbContext.cs:25-28` (indexes are per table)

**What happens:**
- **Same table:** two requests for `bob`, from a double-click or two tabs, both pass the check, and the second `SaveChanges` hits the unique index. That throws `DbUpdateException`, which surfaces as a 500. In Development it shows a full stack trace. The data itself stays correct.
- **Across tables:** a client signup and a company signup with the same email at the same moment both succeed, because no index spans both tables. Later, forgot-password writes the *same* token hash to both rows (`PasswordResetController.cs:43,52`). The link resets the company first, then still works once more for the client. Both rows belong to the same inbox owner, so this is a correctness problem, not a takeover.

**The concept:** a check-then-insert is a race. The database index is the real guard, so catch its error and turn it into a normal message.

**Fix:**
```csharp
// Before
_context.SaveChanges();

// After
try
{
    _context.SaveChanges();
}
catch (DbUpdateException)
{
    ViewBag.ErrorMessage = "That username is already taken.";
    return View("SignUpForm");
}
```
For the cross-table gap, the long-term fix is one `Accounts` table (Username, Email, Password, Role) with unique indexes, which both `Client` and `Company` point to. That's a bigger refactor, fine for later.

---

### L2 · Low · The verification link is a GET that changes state

**Where:** `VerificationController.cs:20-59`

**What an attacker does:** they sign up using `victim@somecompany.com` and their own password. Many corporate mail filters, such as Microsoft Defender Safe Links and Mimecast, open every link in incoming mail to check it. That GET verifies the account even though the victim never clicked anything. The attacker now owns a *verified* FleetDrive account under the victim's address. They can book cars under that identity, and the booking emails go to the victim.

**The concept:** GET requests are supposed to be safe to repeat and prefetch. Anything that changes state should be a POST, which scanners don't submit. Your reset flow already does this correctly: its GET only shows a form.

**Fix:**
```csharp
// Before
[HttpGet]
public IActionResult VerifyEmail(string token) { /* looks up the token and sets IsEmailVerified = true */ }

// After
[HttpGet]
public IActionResult VerifyEmail(string token)
{
    ViewBag.Token = token;              // view: one "Confirm my email" button in a POST form with a hidden token
    return View("ConfirmEmail");
}

[HttpPost]
public IActionResult ConfirmEmail(string token)
{
    // the existing lookup + IsEmailVerified = true + clear token, unchanged
}
```
`AutoValidateAntiforgeryToken` covers the new POST automatically.

---

### L3 · Low · Unverified accounts never expire

**Where:** `SignUpController.cs:49,58`. The duplicate checks count unverified accounts too, and nothing ever removes them.

**What an attacker does:** they register a rival company's brand as a username, plus its owner's email, and never verify. When the real owner signs up, they get "already registered" and "username taken" forever. (They can still recover through Resend and then Forgot password, but that's confusing.)

**The concept:** an unverified account is only a reservation, and a reservation should lapse.

**Fix:** at the start of `ProcessSignUp`, free up stale reservations. They can't hold contracts, because unverified accounts can't log in.
```csharp
// After, before the username/email checks
var now = DateTime.UtcNow;
_context.Clients.RemoveRange(_context.Clients.Where(c =>
    !c.IsEmailVerified && c.VerificationTokenExpiresAt < now &&
    (c.Username == username || c.Email == email)));
_context.Companies.RemoveRange(_context.Companies.Where(c =>
    !c.IsEmailVerified && c.VerificationTokenExpiresAt < now &&
    (c.Username == username || c.Email == email)));
_context.SaveChanges();
```

---

### L4 · Low · Username rules and company impersonation

**Where:** `SignUpController.cs:32-49` (no username validation at all), `FleetService.cs:30` (`c.Username.ToLower() == companyName.ToLower()`)

**What an attacker does:** "acme" is a real company. The attacker registers a company called `Acme`, `acme ` (trailing space) or `аcme` (with a Cyrillic а). In the partner list these look the same as the real one. Clients pick the fake, enter their passport and ID details, and the request goes to the attacker. SQLite compares case-sensitively, so `acme` and `Acme` can both exist. But `FleetService` looks companies up case-insensitively, so clicking one card can open the other company's fleet. A missing username (null) causes a 500.

**The concept:** identifiers that other people see need strict rules (a small allowed character set, trimmed, a fixed length). Uniqueness checks and lookups must use the same comparison.

**Fix:**
```csharp
// SignUpController: After, at the top
username = (username ?? "").Trim();
if (!Regex.IsMatch(username, "^[A-Za-z0-9_.-]{3,30}$"))
{
    ViewBag.ErrorMessage = "Username must be 3–30 characters: letters, numbers, dot, dash or underscore.";
    return View("SignUpForm");
}
var lower = username.ToLowerInvariant();
bool usernameTaken = _context.Companies.Any(c => c.Username.ToLower() == lower)
                  || _context.Clients.Any(c => c.Username.ToLower() == lower);
```
```csharp
// FleetService: Before
.FirstOrDefaultAsync(c => c.Username.ToLower() == companyName.ToLower());

// After
.FirstOrDefaultAsync(c => c.Username == companyName);
```
Even better: put the company Id in the Booking Companies link, not its name.

---

### L5 · Low · Third-party scripts and the reset page

**Where:**
- `Statistics.cshtml:141`: `<script src="https://cdn.jsdelivr.net/npm/chart.js"></script>`, with no version and no `integrity` attribute.
- Every view loads Bootstrap from jsdelivr without `integrity`.
- `ResetPasswordForm.cshtml:11-15` loads CSS from jsdelivr and Google Fonts while the reset token is in the URL.

**What happens:** if a bad chart.js version is ever published (a hijacked npm account is a real attack pattern), it runs at once on your company pages, which show client contract data. Without `integrity`, the browser can't tell the file changed. On the reset page, modern browsers send only your site's origin to third parties, not the full URL, so the token doesn't leak by default. A stated policy makes that guaranteed instead of relying on the default.

**The concept:** Subresource Integrity (SRI) means the browser checks the file's hash before running it. Pinning means you choose when to upgrade.

**Fix:**
```html
<!-- Before -->
<script src="https://cdn.jsdelivr.net/npm/chart.js"></script>

<!-- After (simplest): download the exact version once into wwwroot/lib -->
<script src="~/lib/chart.js/chart.umd.min.js"></script>
```
If you keep the CDN, pin an exact version and add `integrity="sha384-…" crossorigin="anonymous"`, using the hash from the jsdelivr page for that version. On `ResetPasswordForm.cshtml`, inside `<head>`:
```html
<meta name="referrer" content="no-referrer">
```

---

### L6 · Low · A missing password causes a 500, and everything runs as Development

**Where:** `PasswordService.cs:22` catches only `FormatException`. `PasswordHasher` throws `ArgumentNullException` on a null password, so a POST to `ProcessLogin` with an existing username and no password field returns a 500. Signup does the same at `_passwords.Hash(null)`. All three `launchSettings.json` profiles set `ASPNETCORE_ENVIRONMENT=Development`, and in .NET 8 that turns on the developer exception page, which shows the stack trace and your source lines.

**The concept:** expect missing or empty input, and never let a production server run as Development.

**Fix:**
```csharp
// PasswordService.Verify: After, first line
if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(providedPassword)) return false;
```
When you deploy, set `ASPNETCORE_ENVIRONMENT=Production` on the server. Also note that user-secrets are only loaded in Development. On a server, provide `Email__Address` and `Email__AppPassword` as environment variables, or `GmailEmailSender` will throw at startup of any request that needs it.

---

### L7 · Low (bug, not security) · Broken and hard-coded links

**Where:**
- `SignUpForm.cshtml:100`: `<a href="login.html">`. It resolves to `/SignUp/login.html`, which is a **404**.
- `UserDashboard.cshtml:92`: `<a href="settings.html">`. Also a **404**.
- `LoginForm.cshtml:99` and `Home/Index.cshtml:46`: `href="/SignUp/SignUpForm"`. These work, but they break if the app is ever hosted under a sub-path.

None of these is an open redirect. They're fixed internal paths.

**Fix:**
```html
<!-- Before -->
Already have an account? <a href="login.html">Log in</a>

<!-- After -->
Already have an account? <a asp-controller="Login" asp-action="LoginForm">Log in</a>
```
```html
<!-- Before -->
Don't have an account? <a href="/SignUp/SignUpForm">Sign up</a>

<!-- After -->
Don't have an account? <a asp-controller="SignUp" asp-action="SignUpForm">Sign up</a>
```
For `settings.html`, remove the card or point it at a real page once one exists.

---

## Extra checks that passed (not on your list)

- **CSRF:** `AutoValidateAntiforgeryToken` is applied globally (`Program.cs:14`). Every POST form uses tag helpers, so the token is included. Logout is a POST.
- **Authorization (IDOR):** every company action is scoped to the logged-in company. `ContractsOwnedBy` (`DashboardService.cs:18-20`), `DeleteVehicle` (`FleetService.cs:68`), and `UpdateStatus` (Active contracts only, and only two allowed target statuses). A company can't view, accept or decline another company's request by changing the `id`. The client's `selectedCompany` form field isn't trusted for ownership, which is correct: ownership comes from the vehicle.
- **Price tampering:** the total price is calculated on the server from `DailyRate` (`BookingContractRequestController.cs:65`), so the price in the form is display-only.
- **Mass assignment:** the `[Bind]` lists on `NewVehicle` and `NewContract` don't include `CompanyId`, `Status` or `TotalPrice`, and the service overwrites `CompanyId` and `RentalStation`.
- **XSS:** Razor encodes all output. The only `Html.Raw` uses wrap `Json.Serialize` (`Statistics.cshtml`), and that escapes `<` and `>`. `FleetManager` builds options with `new Option(text)`, not HTML.
- **SQL injection:** everything is EF LINQ. There's no `FromSqlRaw` or `ExecuteSql` anywhere.
- **Open redirect:** no `returnUrl` is ever used. Login always redirects to a fixed page.
- **Password storage:** ASP.NET Core `PasswordHasher` (PBKDF2, salted, many iterations).
- **Cookie:** HttpOnly, Secure always, SameSite=Lax, 8-hour absolute lifetime.
- **Clickjacking:** antiforgery adds `X-Frame-Options: SAMEORIGIN` to pages with forms, and Lax cookies aren't sent inside cross-site frames anyway.
- **Database file:** it sits outside `wwwroot`, so `UseStaticFiles` can't serve it.

---

## Suggested fix order

1. **H1**: a small change with the biggest risk.
2. **H2**: decide whether the data was real. If it was, rotate the passwords and rewrite history.
3. **H3 + M2**: one rate-limiter block, plus attributes on four actions. Add the lockout after that.
4. **M6**: the shared `PasswordRules`.
5. **M1**: the security stamp (one migration).
6. **M4, then M3**: the queue first, because the signup enumeration fix depends on it.
7. **M5**: the hold length, the cap, and the "expired" email.
8. The Low items whenever convenient. L7's broken Log in link is a one-line fix worth doing right away.
