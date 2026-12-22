using System.Security.Cryptography;
using System.Text.Json;
using RestaurantFlowAI.Data;

namespace RestaurantFlowAI.Business;

public enum StaffRole { Administrator, Waiter, Cook }

public sealed class RoleAccounts
{
    private sealed record Credential(StaffRole Role, byte[] Salt, byte[] Hash);
    private const int Iterations = 600_000;
    private readonly string path;
    private readonly Func<RestaurantDbContext>? demoContext;
    private readonly SemaphoreSlim login = new(1, 1);

    public RoleAccounts() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RestaurantFlowAI", "role-accounts.json")) { }

    internal RoleAccounts(string path, Func<RestaurantDbContext>? demoContext = null)
    {
        this.path = path;
        this.demoContext = demoContext;
    }

    public bool IsConfigured => File.Exists(path);

    public static string Username(StaffRole role) => role switch
    {
        StaffRole.Administrator => "yonetici",
        StaffRole.Waiter => "garson",
        StaffRole.Cook => "asci",
        _ => throw new BusinessException("Geçersiz rol.")
    };

    public void Initialize(string administrator, string waiter, string cook)
    {
        if (IsConfigured) throw new BusinessException("Rol hesapları zaten kuruldu.");
        string[] passwords = [administrator, waiter, cook];
        int minimum = demoContext is null ? 12 : 7;
        if (passwords.Any(p => p is null || p.Length < minimum || p.Length > 128 || string.IsNullOrWhiteSpace(p)) ||
            passwords.Distinct(StringComparer.Ordinal).Count() != 3)
            throw new BusinessException($"Her rol için farklı, {minimum}–128 karakter uzunluğunda bir parola girin.");

        var credentials = Enum.GetValues<StaffRole>().Select((role, index) =>
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            return new Credential(role, salt, Derive(passwords[index], salt));
        }).ToArray();

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, credentials);
                stream.Flush(true);
            }
            File.Move(temp, path);
        }
        finally { File.Delete(temp); }
    }

    public async Task<RestaurantSession> SignInAsync(StaffRole role, string username, string password)
    {
        await login.WaitAsync().ConfigureAwait(false);
        try
        {
            try { return await Task.Run(() => Verify(role, username, password)).ConfigureAwait(false); }
            catch (BusinessException)
            {
                await Task.Delay(500).ConfigureAwait(false);
                throw;
            }
        }
        finally { login.Release(); }
    }

    private RestaurantSession Verify(StaffRole role, string username, string password)
    {
        if (!IsConfigured) throw new BusinessException("Rol hesapları kurulmadı. Yerel hesap kurulumunu çalıştırın.");
        using var stream = File.OpenRead(path);
        var entries = JsonSerializer.Deserialize<Credential[]>(stream);
        var entry = entries?.SingleOrDefault(e => e.Role == role);
        if (entry?.Salt.Length != 16 || entry.Hash.Length != 32)
            throw new BusinessException("Yerel hesap ayarları okunamadı.");
        if (password is null || password.Length > 128)
            throw new BusinessException("Kullanıcı adı, parola veya seçilen rol geçersiz.");
        byte[] actual = Derive(password, entry.Salt);
        try
        {
            if (!CryptographicOperations.FixedTimeEquals(actual, entry.Hash) ||
                !string.Equals(Username(role), username?.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("Kullanıcı adı, parola veya seçilen rol geçersiz.");
            return new RestaurantSession(role, demoContext);
        }
        finally { CryptographicOperations.ZeroMemory(actual); }
    }

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
}

public sealed class RestaurantSession : IDisposable
{
    private volatile bool closed;
    private readonly Func<RestaurantDbContext>? demoContext;
    public StaffRole Role { get; }
    public bool IsAcademicDemo => demoContext != null;
    public string Username => RoleAccounts.Username(Role);

    internal RestaurantSession(StaffRole role, Func<RestaurantDbContext>? demoContext = null)
    {
        Role = role;
        this.demoContext = demoContext;
    }
    internal void Require(params StaffRole[] allowed)
    {
        if (closed) throw new BusinessException("Oturum kapatıldı. Yeniden giriş yapın.");
        if (!allowed.Contains(Role)) throw new BusinessException("Bu işlem için yetkiniz yok.");
    }

    public RestaurantServices OpenWorkspace() => OpenWorkspace(null);
    internal RestaurantServices OpenWorkspace(Func<RestaurantDbContext>? context)
    {
        Require(StaffRole.Administrator, StaffRole.Waiter, StaffRole.Cook);
        return new RestaurantServices(demoContext ?? context, session: this);
    }

    public void Dispose() => closed = true;
}
