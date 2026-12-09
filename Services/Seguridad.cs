using System.Security.Cryptography;
namespace PaginaWebOficial.Services;
public static class Seguridad
{
 public static string Hash(string password) { byte[] salt=RandomNumberGenerator.GetBytes(16); byte[] hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32); return Convert.ToBase64String(salt)+":"+Convert.ToBase64String(hash); }
 public static bool Verificar(string password,string guardada) { try { var p=guardada.Split(':'); var salt=Convert.FromBase64String(p[0]); var esperado=Convert.FromBase64String(p[1]); var actual=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32); return CryptographicOperations.FixedTimeEquals(actual,esperado); } catch { return false; } }
}
