using ZastitaAPI.Algorithms;
using ZastitaAPI.Models;
using System.Text;
using System.Text.Json;

namespace ZastitaAPI.Services
{
    public class CryptoService
    {
        private readonly A51 a51;
        private readonly XTEA xtea;
        private readonly OFBMode ofb;
        public readonly Blake blake;

        public CryptoService()
        {
            a51 = new A51();
            xtea = new XTEA();
            ofb = new OFBMode();
            blake = new Blake();
        }
        public byte[] EncryptFile(byte[] fileData, string fileName, string algorithm, byte[] key, out FileMetadata metadata)
        {
            if (algorithm.ToUpper().Contains("XTEA")|| algorithm.ToUpper().Contains("OFB"))
             {
                 if (key.Length != 16) Array.Resize(ref key, 16);
             }
            try
            {
                if (fileData == null) throw new ArgumentNullException(nameof(fileData));
                if (key == null) throw new ArgumentNullException(nameof(key));
                if (string.IsNullOrWhiteSpace(algorithm)) throw new ArgumentException("Izaberite algoritam.", nameof(algorithm));

                metadata = new FileMetadata
                {
                    ImeFajla = fileName,
                    VeličinaFajla = fileData.LongLength,
                    VremeKreiranja = DateTime.UtcNow,
                    PrimenjeniAlgoritam = algorithm,
                    HešAlgoritam = "BLAKE"
                };

                byte[] encryptedData;

                switch (algorithm.ToUpperInvariant())
                {
                    case "A5/1":
                        encryptedData = a51.Encrypt(fileData, key);
                        break;
                    case "OFB":
                        var iv = GenerateIV();
                        metadata.IV = Convert.ToBase64String(iv);
                        encryptedData = ofb.Encrypt(fileData, key, iv);
                        break;
                    case "XTEA":
                        encryptedData = xtea.Encrypt(fileData, key);
                        break;
                    default:
                        throw new ArgumentException($"Nepodržan algoritam: {algorithm}");
                }

                metadata.Hash = blake.Hash(fileData);

                string metadataJson = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = false });
                byte[] metadataBytes = Encoding.UTF8.GetBytes(metadataJson);
                byte[] headerLength = BitConverter.GetBytes(metadataBytes.Length);

                byte[] result = new byte[4 + metadataBytes.Length + encryptedData.Length];
                Buffer.BlockCopy(headerLength, 0, result, 0, 4);
                Buffer.BlockCopy(metadataBytes, 0, result, 4, metadataBytes.Length);
                Buffer.BlockCopy(encryptedData, 0, result, 4 + metadataBytes.Length, encryptedData.Length);

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Greška pri enkriptovanju: " + ex);
                throw;
            }
        }

        public byte[] DecryptFile(byte[] encryptedData, FileMetadata metadata, byte[] key)
        {
            if (metadata.PrimenjeniAlgoritam.ToUpper().Contains("XTEA")|| metadata.PrimenjeniAlgoritam.ToUpper().Contains("OFB"))
            {
                if (key.Length != 16)
                {
                    Array.Resize(ref key, 16);
                }
            }
            byte[] decryptedData;

            switch (metadata.PrimenjeniAlgoritam.ToUpper())
            {
               case "A5/1":
                    decryptedData = a51.Decrypt(encryptedData, key);
                    break;

                case "OFB":
                    byte[] iv = Convert.FromBase64String(metadata.IV);
                    decryptedData = ofb.Decrypt(encryptedData, key, iv);
                    break;

                case "XTEA":
                    decryptedData = xtea.Decrypt(encryptedData, key);
                    break;

                default:
                    throw new ArgumentException($"Nepodržan algoritam: {metadata.PrimenjeniAlgoritam}");
            }

            if (decryptedData.Length > metadata.VeličinaFajla)
            {
                byte[] originalSizeData = new byte[metadata.VeličinaFajla];
                Array.Copy(decryptedData, originalSizeData, (int)metadata.VeličinaFajla);
                decryptedData = originalSizeData;
            }

            string computedHash = blake.Hash(decryptedData);

            Console.WriteLine("Izračunat heš: " + computedHash);
            Console.WriteLine("Očekivan heš:  " + metadata.Hash);

            if (!string.Equals(computedHash, metadata.Hash, StringComparison.Ordinal))
            {
                throw new Exception("Heš verifikacija neuspešna. Fajl je oštećen ili je ključ pogrešan.");
            }

            return decryptedData;
        }

        private byte[] GenerateIV()
        {
            byte[] IV = new byte[8];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(IV);
            }
            return IV;
        }

        public string ComputeHash(byte[] data)
        {
            return blake.Hash(data);
        }
    }
}
