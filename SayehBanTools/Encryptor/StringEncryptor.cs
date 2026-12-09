using System.Security.Cryptography;
using System.Text;
namespace SayehBanTools.Encryptor;
/// <summary>
/// کلاس مدیریت رمزگذاری
/// </summary>
public static class StringEncryptor
{
    private const int KeySize = 256; // اندازه کلید 256 بیت
    private const int KeySizeBytes = KeySize / 8; // 32 بایت برای AES-256
    private const int BlockSize = 128; // اندازه بلوک AES همیشه 128 بیت است
    private const int LegacyIvSizeBytes = BlockSize / 8; // 16 بایت برای IV نسخه‌های قدیمی
    private const int SaltSizeBytes = 16; // 128 بیت Salt تصادفی برای هر عملیات رمزنگاری
    private const int NonceSizeBytes = 12; // 96 بیت Nonce استاندارد برای AES-GCM
    private const int TagSizeBytes = 16; // 128 بیت تگ احراز اصالت (AEAD)
    private const int LegacyPbkdf2Iterations = 100_000;
    private const int ModernPbkdf2Iterations = 210_000; // مطابق توصیه OWASP برای PBKDF2-HMAC-SHA512

    private static ReadOnlySpan<byte> V2Magic => "SBE\x02"u8; // پیشوند شناسایی نسخه 2
    private const byte ModeWithoutIv = 0x01;
    private const byte ModeWithIv = 0x02;
    private const int V2HeaderSize = 4 + 1 + SaltSizeBytes + NonceSizeBytes; // 33 بایت
    private const int V2MinPayloadSize = V2HeaderSize + TagSizeBytes; // 49 بایت

    private static ReadOnlySpan<byte> HkdfInfoNoIv => "SayehBanTools.StringEncryptor.v2.NoIV"u8;
    private static ReadOnlySpan<byte> HkdfInfoWithIv => "SayehBanTools.StringEncryptor.v2.WithIV"u8;

    /// <summary>
    /// رمزگذاری امن رشته با AES-256-GCM بدون نیاز به IV ایستا (پیشنهادی برای استفاده جدید)
    /// </summary>
    /// <param name="plainText">متن ورودی</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <returns>رشته رمزنگاری‌شده احراز هویت‌شده به‌صورت Base64</returns>
    public static Task<string> EncryptAsync(string plainText, string passPhrase)
        => RunAsTask(() =>
        {
            ValidateRequired(plainText, nameof(plainText));
            ValidateRequired(passPhrase, nameof(passPhrase));
            return EncryptV2Core(plainText, passPhrase, ivBytes: null);
        });

    /// <summary>
    /// رمزگذاری رشته با استاندارد امنیتی AES-256-GCM (دارای Salt و Nonce تصادفی و تگ احراز اصالت)
    /// </summary>
    /// <param name="plainText">متن ورودی</param>
    /// <param name="initVector">وکتور اولیه (باید 16 بایت باشد؛ به‌عنوان لایه دوم کلید و داده احراز هویت‌شده استفاده می‌شود)</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <returns>رشته رمزنگاری‌شده به‌صورت Base64</returns>
    public static Task<string> EncryptAsync(string plainText, string initVector, string passPhrase)
        => RunAsTask(() =>
        {
            ValidateRequired(plainText, nameof(plainText));
            ValidateRequired(initVector, nameof(initVector));
            ValidateRequired(passPhrase, nameof(passPhrase));

            byte[] ivBytes = GetValidIV(initVector);
            try
            {
                return EncryptV2Core(plainText, passPhrase, ivBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(ivBytes);
            }
        });

    /// <summary>
    /// رمزگشایی رشته رمزنگاری‌شده با متد مدرن (بدون IV)
    /// </summary>
    /// <param name="cipherText">رشته رمزنگاری‌شده (Base64)</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <returns>رشته رمزگشایی‌شده</returns>
    public static Task<string> DecryptAsync(string cipherText, string passPhrase)
        => RunAsTask(() =>
        {
            ValidateRequired(cipherText, nameof(cipherText));
            ValidateRequired(passPhrase, nameof(passPhrase));

            byte[] cipherBytes = Convert.FromBase64String(cipherText);
            if (!HasV2Header(cipherBytes))
                throw new CryptographicException("Invalid or legacy encrypted payload. Use the overload with initVector for legacy data.");

            return DecryptV2Core(cipherBytes, passPhrase, ivBytes: null);
        });

    /// <summary>
    /// رمزگشایی رشته (پشتیبانی از فرمت مدرن AES-256-GCM و سازگاری با داده‌های قدیمی AES-256-CBC)
    /// </summary>
    /// <param name="cipherText">رشته رمزنگاری‌شده (Base64)</param>
    /// <param name="initVector">وکتور اولیه</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <returns>رشته رمزگشایی‌شده</returns>
    public static Task<string> DecryptAsync(string cipherText, string initVector, string passPhrase)
        => DecryptAsync(cipherText, initVector, passPhrase, allowLegacyFallback: true);

    /// <summary>
    /// رمزگشایی رشته با قابلیت غیرفعال‌سازی سازگاری با فرمت قدیمی (Strict Mode برای جلوگیری از حملات Downgrade)
    /// </summary>
    /// <param name="cipherText">رشته رمزنگاری‌شده (Base64)</param>
    /// <param name="initVector">وکتور اولیه</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <param name="allowLegacyFallback">در صورت false بودن، فقط فرمت مدرن احراز هویت‌شده پذیرفته می‌شود</param>
    /// <returns>رشته رمزگشایی‌شده</returns>
    public static Task<string> DecryptAsync(string cipherText, string initVector, string passPhrase, bool allowLegacyFallback)
        => RunAsTask(() =>
        {
            ValidateRequired(cipherText, nameof(cipherText));
            ValidateRequired(initVector, nameof(initVector));
            ValidateRequired(passPhrase, nameof(passPhrase));

            byte[] ivBytes = GetValidIV(initVector);
            try
            {
                byte[] cipherBytes = Convert.FromBase64String(cipherText);

                if (HasV2Header(cipherBytes))
                    return DecryptV2Core(cipherBytes, passPhrase, ivBytes);

                if (!allowLegacyFallback)
                    throw new CryptographicException("Legacy unauthenticated ciphertext is rejected in strict mode.");

                return DecryptLegacyV1Core(cipherBytes, ivBytes, passPhrase);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(ivBytes);
            }
        });

    /// <summary>
    /// رمزگشایی رشته اتصال (فرمت مدرن بدون IV)
    /// </summary>
    /// <param name="plainText">رشته ورودی</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <returns>رشته رمزگشایی‌شده</returns>
    public static async Task<string> DecryptConnectionStringAsync(string plainText, string passPhrase)
    {
        ValidateRequired(plainText, nameof(plainText));
        ValidateRequired(passPhrase, nameof(passPhrase));
        return await DecryptConnectionStringCoreAsync(plainText, cipher => DecryptAsync(cipher, passPhrase));
    }

    /// <summary>
    /// رمزگشایی رشته اتصال
    /// </summary>
    /// <param name="plainText">رشته ورودی</param>
    /// <param name="initVector">وکتور اولیه</param>
    /// <param name="passPhrase">عبارت عبور</param>
    /// <returns>رشته رمزگشایی‌شده</returns>
    public static async Task<string> DecryptConnectionStringAsync(string plainText, string initVector, string passPhrase)
    {
        ValidateRequired(plainText, nameof(plainText));
        ValidateRequired(initVector, nameof(initVector));
        ValidateRequired(passPhrase, nameof(passPhrase));
        return await DecryptConnectionStringCoreAsync(plainText, cipher => DecryptAsync(cipher, initVector, passPhrase));
    }

    /// <summary>
    /// بررسی می‌کند که آیا رشته رمزنگاری‌شده با فرمت مدرن و احراز هویت‌شده (v2) تولید شده است یا خیر
    /// </summary>
    /// <param name="cipherText">رشته رمزنگاری‌شده (Base64)</param>
    /// <returns>true اگر فرمت مدرن باشد، در غیر این صورت false</returns>
    public static bool IsModernEncryptedFormat(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
            return false;

        try
        {
            byte[] cipherBytes = Convert.FromBase64String(cipherText);
            return HasV2Header(cipherBytes) && cipherBytes.Length >= V2MinPayloadSize;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static async Task<string> DecryptConnectionStringCoreAsync(string plainText, Func<string, Task<string>> decryptFunc)
    {
        int separatorIndex = plainText.IndexOf("||", StringComparison.Ordinal);
        if (separatorIndex == -1)
        {
            return await decryptFunc(plainText);
        }

        string prefix = plainText.Substring(0, separatorIndex);
        string cipherText = plainText.Substring(separatorIndex + 2);

        try
        {
            string decrypted = await decryptFunc(cipherText);
            return prefix + decrypted;
        }
        catch (Exception ex)
        {
            Infrastructure.Diagnostics.PackageDiagnosticsBridge.ReportWarning(
                "StringEncryptor.DecryptConnectionStringAsync",
                "DECRYPT_WARNING",
                "رمزگشایی رشته اتصال ناموفق بود و مقدار خالی برگردانده شد.",
                ex);
            return string.Empty;
        }
    }

    private static Task<string> RunAsTask(Func<string> action)
    {
        try
        {
            return Task.FromResult(action());
        }
        catch (Exception ex)
        {
            return Task.FromException<string>(ex);
        }
    }

    private static void ValidateRequired(string value, string paramName)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentNullException(paramName);
    }

    private static string EncryptV2Core(string plainText, string passPhrase, byte[]? ivBytes)
    {
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        Span<byte> aesKey = stackalloc byte[KeySizeBytes];

        try
        {
            byte[] output = new byte[V2HeaderSize + TagSizeBytes + plainBytes.Length];
            V2Magic.CopyTo(output.AsSpan(0, 4));
            output[4] = ivBytes is null ? ModeWithoutIv : ModeWithIv;

            Span<byte> salt = output.AsSpan(5, SaltSizeBytes);
            RandomNumberGenerator.Fill(salt);

            Span<byte> nonce = output.AsSpan(5 + SaltSizeBytes, NonceSizeBytes);
            RandomNumberGenerator.Fill(nonce);

            Span<byte> tag = output.AsSpan(V2HeaderSize, TagSizeBytes);
            Span<byte> cipherTextSpan = output.AsSpan(V2HeaderSize + TagSizeBytes, plainBytes.Length);

            DeriveV2Key(passPhrase, salt, ivBytes, aesKey);

            Span<byte> associatedData = stackalloc byte[V2HeaderSize + (ivBytes?.Length ?? 0)];
            BuildAssociatedData(output.AsSpan(0, V2HeaderSize), ivBytes, associatedData);

            using AesGcm aesGcm = new AesGcm(aesKey, TagSizeBytes);
            aesGcm.Encrypt(nonce, plainBytes, cipherTextSpan, tag, associatedData);

            return Convert.ToBase64String(output);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
            CryptographicOperations.ZeroMemory(aesKey);
        }
    }

    private static string DecryptV2Core(byte[] cipherBytes, string passPhrase, byte[]? ivBytes)
    {
        if (cipherBytes.Length < V2MinPayloadSize)
            throw new CryptographicException("Invalid encrypted payload length.");

        byte mode = cipherBytes[4];
        if (ivBytes is null && mode != ModeWithoutIv)
            throw new CryptographicException("This ciphertext requires an initVector for decryption.");
        if (ivBytes is not null && mode != ModeWithIv)
            throw new CryptographicException("This ciphertext was encrypted without an initVector.");

        ReadOnlySpan<byte> salt = cipherBytes.AsSpan(5, SaltSizeBytes);
        ReadOnlySpan<byte> nonce = cipherBytes.AsSpan(5 + SaltSizeBytes, NonceSizeBytes);
        ReadOnlySpan<byte> tag = cipherBytes.AsSpan(V2HeaderSize, TagSizeBytes);
        ReadOnlySpan<byte> cipherTextSpan = cipherBytes.AsSpan(V2HeaderSize + TagSizeBytes);

        byte[] plainBytes = new byte[cipherTextSpan.Length];
        Span<byte> aesKey = stackalloc byte[KeySizeBytes];

        try
        {
            DeriveV2Key(passPhrase, salt, ivBytes, aesKey);

            Span<byte> associatedData = stackalloc byte[V2HeaderSize + (ivBytes?.Length ?? 0)];
            BuildAssociatedData(cipherBytes.AsSpan(0, V2HeaderSize), ivBytes, associatedData);

            using AesGcm aesGcm = new AesGcm(aesKey, TagSizeBytes);
            aesGcm.Decrypt(nonce, cipherTextSpan, tag, plainBytes, associatedData);

            return Encoding.UTF8.GetString(plainBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
            CryptographicOperations.ZeroMemory(aesKey);
        }
    }

    private static void BuildAssociatedData(ReadOnlySpan<byte> header, byte[]? ivBytes, Span<byte> destination)
    {
        header.CopyTo(destination);
        if (ivBytes is not null)
            ivBytes.CopyTo(destination.Slice(V2HeaderSize));
    }

    private static string DecryptLegacyV1Core(byte[] cipherBytes, byte[] ivBytes, string passPhrase)
    {
        byte[] keyBytes = DeriveLegacyKeyFromPassPhrase(passPhrase);
        try
        {
            using Aes aes = Aes.Create();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = keyBytes;
            aes.IV = ivBytes;

            using ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using MemoryStream ms = new MemoryStream(cipherBytes);
            using CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using StreamReader sr = new StreamReader(cs);
            return sr.ReadToEnd();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keyBytes);
        }
    }

    private static bool HasV2Header(byte[] cipherBytes)
        => cipherBytes.Length >= 4 && cipherBytes.AsSpan(0, 4).SequenceEqual(V2Magic);

    /// <summary>
    /// تولید IV معتبر از رشته ورودی
    /// </summary>
    private static byte[] GetValidIV(string initVector)
    {
        if (string.IsNullOrEmpty(initVector))
            throw new ArgumentNullException(nameof(initVector));

        byte[] ivBytes = Encoding.UTF8.GetBytes(initVector);
        if (ivBytes.Length != LegacyIvSizeBytes)
            throw new ArgumentException("IV must be exactly 16 bytes for AES.", nameof(initVector));

        return ivBytes;
    }

    /// <summary>
    /// اشتقاق کلید مدرن با PBKDF2-HMAC-SHA512 همراه با Salt تصادفی و HKDF-SHA512 برای جداسازی دامنه
    /// </summary>
    private static void DeriveV2Key(string passPhrase, ReadOnlySpan<byte> salt, byte[]? ivBytes, Span<byte> destinationKey)
    {
        byte[] passBytes = Encoding.UTF8.GetBytes(passPhrase);
        Span<byte> masterKey = stackalloc byte[KeySizeBytes];

        try
        {
            Rfc2898DeriveBytes.Pbkdf2(
                password: passBytes,
                salt: salt,
                destination: masterKey,
                iterations: ModernPbkdf2Iterations,
                hashAlgorithm: HashAlgorithmName.SHA512);

            ReadOnlySpan<byte> hkdfSalt = ivBytes is null ? ReadOnlySpan<byte>.Empty : ivBytes;
            ReadOnlySpan<byte> hkdfInfo = ivBytes is null ? HkdfInfoNoIv : HkdfInfoWithIv;

            HKDF.DeriveKey(
                hashAlgorithmName: HashAlgorithmName.SHA512,
                ikm: masterKey,
                output: destinationKey,
                salt: hkdfSalt,
                info: hkdfInfo);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passBytes);
            CryptographicOperations.ZeroMemory(masterKey);
        }
    }

    /// <summary>
    /// تولید کلید قدیمی از عبارت عبور با PBKDF2 (صرفاً جهت پشتیبانی از رمزگشایی داده‌های قدیمی)
    /// </summary>
    private static byte[] DeriveLegacyKeyFromPassPhrase(string passPhrase)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password: passPhrase,
            salt: Array.Empty<byte>(),
            iterations: LegacyPbkdf2Iterations,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: KeySizeBytes);
    }
}
/*
 طریقه استفاده از دستور
// روش پیشنهادی (بدون نیاز به IV ایستا):
string encryptedText = await StringEncryptor.EncryptAsync(plainText, passPhrase);
string decryptedText = await StringEncryptor.DecryptAsync(encryptedText, passPhrase);

// روش سازگار با نسخه‌های قبل (دارای لایه دوم کلید با initVector):
string encryptedText = await StringEncryptor.EncryptAsync(plainText, initVector, passPhrase);
string decryptedText = await StringEncryptor.DecryptAsync(encryptedText, initVector, passPhrase);
 */
