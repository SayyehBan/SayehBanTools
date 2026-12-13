using System.Security.Cryptography;
using System.Text;
using SayehBanTools.Encryptor;

namespace SayehBanToolsTest.Encryptor;
/// <summary>
/// تست رمزنگاری و رمزگشایی
/// </summary>
public class StringEncryptorTests
{
    private const string TestPassPhrase = "MySecurePassPhrase123";
    private const string TestInitVector = "1234567890123456"; // دقیقاً 16 بایت
    private const string TestPlainText = "Hello, World!";

    // تست رمزگذاری و رمزگشایی رشته
    [Fact]
    public async Task EncryptAndDecryptAsync_ValidInput_ReturnsOriginalText()
    {
        // توضیح: بررسی می‌کند که آیا متد EncryptAsync رشته را رمزگذاری کرده و متد DecryptAsync همان رشته اصلی را بازمی‌گرداند
        string encrypted = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);
        string decrypted = await StringEncryptor.DecryptAsync(encrypted, TestInitVector, TestPassPhrase);
        Assert.Equal(TestPlainText, decrypted);
    }

    // تست رمزگذاری با ورودی خالی
    [Fact]
    public async Task EncryptAsync_EmptyPlainText_ThrowsArgumentNullException()
    {
        // توضیح: بررسی می‌کند که آیا متد EncryptAsync برای رشته ورودی خالی استثنای ArgumentNullException پرتاب می‌کند
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            StringEncryptor.EncryptAsync("", TestInitVector, TestPassPhrase));
    }

    // تست رمزگذاری با وکتور اولیه خالی
    [Fact]
    public async Task EncryptAsync_EmptyInitVector_ThrowsArgumentNullException()
    {
        // توضیح: بررسی می‌کند که آیا متد EncryptAsync برای وکتور اولیه خالی استثنای ArgumentNullException پرتاب می‌کند
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            StringEncryptor.EncryptAsync(TestPlainText, "", TestPassPhrase));
    }

    // تست رمزگذاری با عبارت عبور خالی
    [Fact]
    public async Task EncryptAsync_EmptyPassPhrase_ThrowsArgumentNullException()
    {
        // توضیح: بررسی می‌کند که آیا متد EncryptAsync برای عبارت عبور خالی استثنای ArgumentNullException پرتاب می‌کند
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, ""));
    }

    // تست رمزگشایی با ورودی نامعتبر (Base64 نامعتبر)
    [Fact]
    public async Task DecryptAsync_InvalidBase64_ThrowsFormatException()
    {
        // توضیح: بررسی می‌کند که آیا متد DecryptAsync برای رشته رمزنگاری‌شده نامعتبر (غیر Base64) استثنای FormatException پرتاب می‌کند
        await Assert.ThrowsAsync<FormatException>(() =>
            StringEncryptor.DecryptAsync("InvalidBase64!", TestInitVector, TestPassPhrase));
    }

    // تست رمزگشایی رشته اتصال بدون جداکننده
    [Fact]
    public async Task DecryptConnectionStringAsync_NoSeparator_DecryptsCorrectly()
    {
        // توضیح: بررسی می‌کند که آیا متد DecryptConnectionStringAsync برای رشته بدون جداکننده، رمزگشایی را به‌درستی انجام می‌دهد
        string encrypted = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);
        string result = await StringEncryptor.DecryptConnectionStringAsync(encrypted, TestInitVector, TestPassPhrase);
        Assert.Equal(TestPlainText, result);
    }

    // تست رمزگشایی رشته اتصال با جداکننده
    [Fact]
    public async Task DecryptConnectionStringAsync_WithSeparator_DecryptsWithPrefix()
    {
        // توضیح: بررسی می‌کند که آیا متد DecryptConnectionStringAsync برای رشته با جداکننده، پیشوند را حفظ کرده و رمزگشایی را انجام می‌دهد
        string prefix = "prefix:";
        string encrypted = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);
        string input = $"{prefix}||{encrypted}";
        string result = await StringEncryptor.DecryptConnectionStringAsync(input, TestInitVector, TestPassPhrase);
        Assert.Equal($"{prefix}{TestPlainText}", result);
    }

    // تست رمزگشایی رشته اتصال با ورودی رمزنگاری‌شده نامعتبر
    [Fact]
    public async Task DecryptConnectionStringAsync_InvalidCipherText_ReturnsEmptyString()
    {
        // توضیح: بررسی می‌کند که آیا متد DecryptConnectionStringAsync برای رشته رمزنگاری‌شده نامعتبر، رشته خالی بازمی‌گرداند
        string input = "prefix:||InvalidBase64!";
        string result = await StringEncryptor.DecryptConnectionStringAsync(input, TestInitVector, TestPassPhrase);
        Assert.Equal("", result);
    }

    // تست وکتور اولیه با طول نامعتبر
    [Fact]
    public async Task EncryptAsync_InvalidIVLength_ThrowsArgumentException()
    {
        // توضیح: بررسی می‌کند که آیا متد EncryptAsync برای وکتور اولیه با طول نامناسب (غیر 16 بایت) استثنای ArgumentException پرتاب می‌کند
        string invalidIV = "12345"; // کمتر از 16 بایت
        await Assert.ThrowsAsync<ArgumentException>(() =>
            StringEncryptor.EncryptAsync(TestPlainText, invalidIV, TestPassPhrase));
    }

    // تست تولید کلید از عبارت عبور
    [Fact]
    public async Task EncryptAsync_DifferentPassPhrases_ProducesDifferentEncryptedOutput()
    {
        // توضیح: بررسی می‌کند که آیا استفاده از عبارت‌های عبور متفاوت، خروجی‌های رمزنگاری متفاوتی تولید می‌کند
        string passPhrase1 = "PassPhrase1";
        string passPhrase2 = "PassPhrase2";
        string encrypted1 = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, passPhrase1);
        string encrypted2 = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, passPhrase2);
        Assert.NotEqual(encrypted1, encrypted2);
    }

    // تست یکسان بودن خروجی رمزنگاری برای ورودی و کلیدهای یکسان
    [Fact]
    public async Task EncryptAsync_SameInputTwice_ProducesSameCiphertextAndBothDecrypt()
    {
        string encrypted1 = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);
        string encrypted2 = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);

        Assert.Equal(encrypted1, encrypted2);
        Assert.Equal(TestPlainText, await StringEncryptor.DecryptAsync(encrypted1, TestInitVector, TestPassPhrase));
        Assert.Equal(TestPlainText, await StringEncryptor.DecryptAsync(encrypted2, TestInitVector, TestPassPhrase));
    }

    [Fact]
    public async Task EncryptAsync_SameInputWithoutIV_ProducesSameCiphertext()
    {
        string encrypted1 = await StringEncryptor.EncryptAsync(TestPlainText, TestPassPhrase);
        string encrypted2 = await StringEncryptor.EncryptAsync(TestPlainText, TestPassPhrase);

        Assert.Equal(encrypted1, encrypted2);
        Assert.Equal(TestPlainText, await StringEncryptor.DecryptAsync(encrypted1, TestPassPhrase));
    }

    // تست متد مدرن بدون نیاز به IV ایستا همراه با متن فارسی و یونیکد
    [Fact]
    public async Task EncryptAndDecryptAsync_WithoutInitVector_SupportsUnicodeAndReturnsOriginalText()
    {
        const string unicodeText = "رمز عبور آزمایشی: سایه‌بان 🔐";
        string encrypted = await StringEncryptor.EncryptAsync(unicodeText, TestPassPhrase);
        string encryptedAgain = await StringEncryptor.EncryptAsync(unicodeText, TestPassPhrase);
        string decrypted = await StringEncryptor.DecryptAsync(encrypted, TestPassPhrase);

        Assert.True(StringEncryptor.IsModernEncryptedFormat(encrypted));
        Assert.Equal(encrypted, encryptedAgain);
        Assert.Equal(unicodeText, decrypted);
    }

    // تست کشف دستکاری متن رمزنگاری‌شده (حمله Bit-Flipping / Tampering)
    [Fact]
    public async Task DecryptAsync_TamperedCiphertext_ThrowsCryptographicException()
    {
        string encrypted = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);
        byte[] bytes = Convert.FromBase64String(encrypted);
        bytes[^1] ^= 0xFF; // تغییر آخرین بایت متن رمزنگاری‌شده
        string tampered = Convert.ToBase64String(bytes);

        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(tampered, TestInitVector, TestPassPhrase));
    }

    // تست کشف دستکاری تگ احراز اصالت (GCM Tag)
    [Fact]
    public async Task DecryptAsync_WithoutIV_TamperedTag_ThrowsCryptographicException()
    {
        string encrypted = await StringEncryptor.EncryptAsync(TestPlainText, TestPassPhrase);
        byte[] bytes = Convert.FromBase64String(encrypted);
        bytes[^1] ^= 0x01; // تغییر یک بیت در تگ احراز اصالت
        string tampered = Convert.ToBase64String(bytes);

        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(tampered, TestPassPhrase));
    }

    // تست خطا هنگام تغییر عبارت عبور یا IV
    [Fact]
    public async Task DecryptAsync_WrongPassPhraseOrWrongIV_ThrowsCryptographicException()
    {
        string encrypted = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);

        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(encrypted, TestInitVector, "WrongPassPhrase"));

        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(encrypted, "6543210987654321", TestPassPhrase));
    }

    // تست عدم امکان رمزگشایی بین دو حالت با IV و بدون IV
    [Fact]
    public async Task DecryptAsync_ModeMismatch_ThrowsCryptographicException()
    {
        string encryptedWithoutIv = await StringEncryptor.EncryptAsync(TestPlainText, TestPassPhrase);
        string encryptedWithIv = await StringEncryptor.EncryptAsync(TestPlainText, TestInitVector, TestPassPhrase);

        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(encryptedWithoutIv, TestInitVector, TestPassPhrase));

        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(encryptedWithIv, TestPassPhrase));
    }

    // تست پشتیبانی از رمزگشایی داده‌های قدیمی (v1 CBC) و مسدودسازی آن در حالت Strict
    [Fact]
    public async Task DecryptAsync_LegacyV1Ciphertext_SucceedsWithFallbackAndFailsInStrictMode()
    {
        string legacyCipherText = EncryptLegacyV1ForTest(TestPlainText, TestInitVector, TestPassPhrase);

        Assert.False(StringEncryptor.IsModernEncryptedFormat(legacyCipherText));

        string decrypted = await StringEncryptor.DecryptAsync(legacyCipherText, TestInitVector, TestPassPhrase);
        Assert.Equal(TestPlainText, decrypted);

        await Assert.ThrowsAsync<CryptographicException>(() =>
            StringEncryptor.DecryptAsync(legacyCipherText, TestInitVector, TestPassPhrase, allowLegacyFallback: false));
    }

    [Fact]
    public async Task DecryptAsync_LegacyV2Ciphertext_RemainsSupported()
    {
        string legacyCipherText = EncryptV2ForTest(TestPlainText, TestInitVector, TestPassPhrase);

        Assert.True(StringEncryptor.IsModernEncryptedFormat(legacyCipherText));
        Assert.Equal(TestPlainText, await StringEncryptor.DecryptAsync(legacyCipherText, TestInitVector, TestPassPhrase));
    }

    // تست رمزگشایی رشته اتصال در فرمت مدرن بدون IV
    [Fact]
    public async Task DecryptConnectionStringAsync_WithoutIV_WithSeparator_DecryptsWithPrefix()
    {
        const string prefix = "Server=.;Password=";
        string encrypted = await StringEncryptor.EncryptAsync("Secret@123", TestPassPhrase);
        string input = $"{prefix}||{encrypted}";

        string result = await StringEncryptor.DecryptConnectionStringAsync(input, TestPassPhrase);
        Assert.Equal($"{prefix}Secret@123", result);
    }

    private static string EncryptLegacyV1ForTest(string plainText, string initVector, string passPhrase)
    {
        byte[] ivBytes = Encoding.UTF8.GetBytes(initVector);
        byte[] keyBytes = Rfc2898DeriveBytes.Pbkdf2(
            password: passPhrase,
            salt: Array.Empty<byte>(),
            iterations: 100_000,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: 32);
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);

        using Aes aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = keyBytes;
        aes.IV = ivBytes;

        using ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        using MemoryStream ms = new MemoryStream();
        using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
        {
            cs.Write(plainBytes, 0, plainBytes.Length);
            cs.FlushFinalBlock();
        }
        return Convert.ToBase64String(ms.ToArray());
    }

    private static string EncryptV2ForTest(string plainText, string initVector, string passPhrase)
    {
        const int saltSize = 16;
        const int nonceSize = 12;
        const int tagSize = 16;
        const int headerSize = 4 + 1 + saltSize + nonceSize;

        byte[] ivBytes = Encoding.UTF8.GetBytes(initVector);
        byte[] salt = Enumerable.Range(0, saltSize).Select(value => (byte)value).ToArray();
        byte[] nonce = Enumerable.Range(0, nonceSize).Select(value => (byte)(value + 1)).ToArray();
        byte[] passBytes = Encoding.UTF8.GetBytes(passPhrase);
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        Span<byte> masterKey = stackalloc byte[32];
        Span<byte> aesKey = stackalloc byte[32];

        try
        {
            Rfc2898DeriveBytes.Pbkdf2(
                passBytes,
                salt,
                masterKey,
                210_000,
                HashAlgorithmName.SHA512);
            HKDF.DeriveKey(
                HashAlgorithmName.SHA512,
                masterKey,
                aesKey,
                ivBytes,
                "SayehBanTools.StringEncryptor.v2.WithIV"u8);

            byte[] output = new byte[headerSize + tagSize + plainBytes.Length];
            "SBE\x02"u8.CopyTo(output);
            output[4] = 0x02;
            salt.CopyTo(output, 5);
            nonce.CopyTo(output, 5 + saltSize);

            Span<byte> tag = output.AsSpan(headerSize, tagSize);
            Span<byte> cipherText = output.AsSpan(headerSize + tagSize);
            byte[] associatedData = new byte[headerSize + ivBytes.Length];
            output.AsSpan(0, headerSize).CopyTo(associatedData);
            ivBytes.CopyTo(associatedData, headerSize);

            using AesGcm aesGcm = new AesGcm(aesKey, tagSize);
            aesGcm.Encrypt(nonce, plainBytes, cipherText, tag, associatedData);
            return Convert.ToBase64String(output);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passBytes);
            CryptographicOperations.ZeroMemory(plainBytes);
            CryptographicOperations.ZeroMemory(masterKey);
            CryptographicOperations.ZeroMemory(aesKey);
        }
    }
}