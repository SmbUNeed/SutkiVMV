using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Auth;
using SutkiVMVCS.DTOs.Clients;
using SutkiVMVCS.Mappers;
using SutkiVMVCS.Services.Helpers;
using SutkiVMVCS.Services.Messaging;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Services.Security
{
    public class AuthService
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly PasswordHasher _passwordHasher;
        private readonly JwtTokenService _jwtTokenService;
        private readonly NotificationDispatchService _notificationService;

        public AuthService(AppDbContext context, IEmailService emailService, PasswordHasher passwordHasher, JwtTokenService jwtTokenService, NotificationDispatchService notificationService)
        {
            _context = context;
            _emailService = emailService;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _notificationService = notificationService;
        }

        public async Task<ServiceResult<object>> RegisterAsync(RegisterDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
                return ServiceResult<object>.Fail("Email не заполнен", 400);
            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return ServiceResult<object>.Fail("Пароль должен содержать минимум 6 символов", 400);

            var email = dto.Email.Trim().ToLowerInvariant();
            var phone = PhoneHelper.Normalize(dto.PhoneNumber)!;

            if (await _context.ClientsTrigramsAnyAsync(c => c.EmailTrigram, c => c.Email, dto.Email, q => q.Where(cl => cl.UserId != null)))
                return ServiceResult<object>.Fail("Пользователь с таким email уже существует", 409);

            var oldPending = await _context.PendingRegistrations
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Email == dto.Email, ct);
            if (oldPending != null)
                _context.PendingRegistrations.Remove(oldPending);

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

            _context.PendingRegistrations.Add(new PendingRegistration
            {
                Email = email,
                PasswordHash = _passwordHasher.Hash(dto.Password),
                FullName = dto.FullName.Trim(),
                PhoneNumber = phone,
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            });
            await _context.SaveChangesAsync(ct);

            var confirmUrl = $"https://sutkivmv.ru/confirm-email.html?token={token}&email={Uri.EscapeDataString(dto.Email)}";
            try
            {
                await _emailService.SendConfirmationEmailAsync(dto.Email, confirmUrl);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR] {ex}");
                return ServiceResult<object>.Fail("Не удалось отправить письмо, попробуйте ещё раз.", 502);
            }

            return ServiceResult<object>.Ok(new { message = "Проверьте почту — мы отправили письмо для подтверждения." });
        }

        public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
                return ServiceResult<AuthResponseDto>.Fail("Email не заполнен", 400);

            dto.Email = dto.Email.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(dto.Password))
                return ServiceResult<AuthResponseDto>.Fail("Пароль не заполнен", 400);

            var client = await _context.ClientsTrigramsFirstOrDefault(c => c.EmailTrigram, c => c.Email, dto.Email, q => q.Include(c => c.User));

            var user = client?.User;

            if (user == null || !_passwordHasher.Verify(dto.Password, user.PasswordHash))
                return ServiceResult<AuthResponseDto>.Fail("Неверный email или пароль", 401);

            return ServiceResult<AuthResponseDto>.Ok(new AuthResponseDto
            {
                Token = _jwtTokenService.GenerateToken(user, client!.Email ?? ""),
                User = client.ToUserDto()
            });
        }

        public async Task<ServiceResult<UserDto>> GetMeAsync(int userId, CancellationToken ct)
        {
            var client = await _context.Clients
                .AsNoTracking()
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.UserId == userId, ct);
            if (client?.User == null)
                return ServiceResult<UserDto>.Fail("Пользователь не найден", 404);

            return ServiceResult<UserDto>.Ok(client.ToUserDto());
        }

        public async Task<ServiceResult<UserDto>> UpdateProfileAsync(int userId, UpdateProfileDto dto, CancellationToken ct)
        {
            var client = await _context.Clients
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.UserId == userId, ct);

            if (client?.User == null) return ServiceResult<UserDto>.Fail("Пользователь не найден", 404);

            if (!string.IsNullOrWhiteSpace(dto.NewPassword))
            {
                if (dto.NewPassword.Length < 6)
                    return ServiceResult<UserDto>.Fail("Пароль должен содержать минимум 6 символов", 400);
                client.User.PasswordHash = _passwordHasher.Hash(dto.NewPassword);
            }

            client.FullName = dto.FullName.Trim();

            var normalizedPhone = PhoneHelper.Normalize(dto.PhoneNumber.Trim());
            if (normalizedPhone == null
                || await _context.ClientsTrigramsAnyAsync(c => c.PhoneNumberTrigram, c => c.PhoneNumber, normalizedPhone))
                return ServiceResult<UserDto>.Fail("Некорректный номер телефона", 400);

            client.PhoneNumber = normalizedPhone;

            await _context.SaveChangesAsync(ct);
            return ServiceResult<UserDto>.Ok(client.ToUserDto());
        }

        public async Task<ServiceResult<object>> ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Token))
                return ServiceResult<object>.Fail("Неверные данные", 400);

            var email = dto.Email.Trim().ToLowerInvariant();

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(p => p.Email == email && p.Token == dto.Token, ct);

            if (pending == null || pending.ExpiresAt < DateTime.UtcNow)
                return ServiceResult<object>.Fail("Ссылка недействительна или истекла", 400);

            await using var tx = await _context.Database.BeginTransactionAsync(ct);

            var user = new User
            {
                PasswordHash = pending.PasswordHash,
                Role = "User",
                CreatedAt = DateTime.UtcNow,
                EmailConfirmed = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync(ct);

            var client = await _context.ClientsTrigramsFirstOrDefault(c => c.PhoneNumberTrigram, c => c.PhoneNumber, pending.PhoneNumber);
            if (client == null)
            {
                _context.Clients.Add(new Client
                {
                    FullName = pending.FullName,
                    PhoneNumber = pending.PhoneNumber,
                    Email = pending.Email,
                    UserId = user.Id
                });
            }
            else
            {
                client.UserId = user.Id;
                client.FullName = pending.FullName;
                client.Email = pending.Email;
            }

            _context.PendingRegistrations.Remove(pending);
            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<object>.Ok(new { message = "Email подтверждён! Теперь вы можете войти." });
        }

        public async Task<ServiceResult<object>> RequestPasswordResetAsync(string emailInput, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(emailInput))
                return ServiceResult<object>.Fail("Email не заполнен", 400);

            var email = emailInput.Trim().ToLowerInvariant();
            var client = await _context.ClientsTrigramsFirstOrDefault(
                c => c.EmailTrigram, c => c.Email, email, q => q.Include(cl => cl.User));

            if (client == null)
                return ServiceResult<object>.Fail("Клиент не найден", 400);

            if (client.User == null)
                return ServiceResult<object>.Fail("Данный e-mail не зарегистрирован", 400);

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            client.User.PasswordResetToken = token;
            client.User.PasswordResetExpiry = DateTime.UtcNow.AddHours(1);
            await _context.SaveChangesAsync(ct);

            var confirmUrl = $"https://sutkivmv.ru/change-password.html?token={token}&email={Uri.EscapeDataString(email)}";
            try
            {
                await _emailService.SendChangePasswordAsync(email, confirmUrl);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR] {ex.Message}");
            }

            return ServiceResult<object>.Ok(new { message = "Проверьте почту — мы отправили письмо для изменения пароля." });
        }

        public async Task<ServiceResult<object>> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Token) ||
                string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
                return ServiceResult<object>.Fail("Неверные данные", 400);

            var email = dto.Email.Trim().ToLowerInvariant();
            var client = await _context.ClientsTrigramsFirstOrDefault(
                c => c.EmailTrigram, c => c.Email, email, q => q.Include(cl => cl.User));

            var user = client?.User;
            if (user == null ||
                user.PasswordResetToken != dto.Token ||
                user.PasswordResetExpiry <= DateTime.UtcNow)
                return ServiceResult<object>.Fail("Ссылка недействительна или истекла", 400);

            user.PasswordHash = _passwordHasher.Hash(dto.NewPassword);
            user.PasswordResetToken = null;
            user.PasswordResetExpiry = null;
            await _context.SaveChangesAsync(ct);

            return ServiceResult<object>.Ok(new { message = "Пароль успешно изменён" });
        }

        public async Task<List<object>> GetUsersListAsync(CancellationToken ct)
        {
            return await _context.Clients.AsNoTracking()
            .Where(c => c.UserId != null)
            .Include(c => c.User)
            .Select(c => (object)new
            {
                c.Id,
                c.Email,
                c.FullName,
                c.PhoneNumber,
                c.User!.Role,
                c.User.CreatedAt,
                c.User.EmailConfirmed
            }).ToListAsync(ct);
        }
    }
}
