namespace ZastitaAPI.Algorithms
{
    public class XTEA
    {
        private const uint DELTA = 0x9E3779B9;
        private const int ROUNDS = 32;

        public byte[] Encrypt(byte[] plaintext, byte[] key)
        {
            if (key.Length != 16)
                throw new ArgumentException("Ključ mora da ima 16 bajtova.");

            uint[] kljuc = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                kljuc[i] = BitConverter.ToUInt32(key, i * 4);
            }

            int newPlaintextLength = ((plaintext.Length + 7) / 8) * 8;
            byte[] newPlaintext = new byte[newPlaintextLength];
            Array.Copy(plaintext, newPlaintext, plaintext.Length);
            byte[] cyphertext = new byte[newPlaintextLength];

            for (int i = 0; i < newPlaintextLength; i += 8)
            {
                uint v0 = BitConverter.ToUInt32(newPlaintext, i);
                uint v1 = BitConverter.ToUInt32(newPlaintext, i + 4);

                EncryptBlock(ref v0, ref v1, kljuc);

                BitConverter.GetBytes(v0).CopyTo(cyphertext, i);
                BitConverter.GetBytes(v1).CopyTo(cyphertext, i + 4);
            }
            return cyphertext;
        }
        public byte[] Decrypt(byte[] cyphertext, byte[] key)
        {
            if (key.Length != 16)
                throw new ArgumentException("Ključ mora da ima 16 bajtova.");
            
            uint[] kljuc = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                kljuc[i] = BitConverter.ToUInt32(key, i * 4);
            }
            
            byte[] plaintext = new byte[cyphertext.Length];

            for (int i = 0; i < cyphertext.Length; i += 8)
            {
                uint v0 = BitConverter.ToUInt32(cyphertext, i);
                uint v1 = BitConverter.ToUInt32(cyphertext, i + 4);

                DecryptBlock(ref v0, ref v1, kljuc);

                BitConverter.GetBytes(v0).CopyTo(plaintext, i);
                BitConverter.GetBytes(v1).CopyTo(plaintext, i + 4);
            }

            return plaintext;
        }
        private static void EncryptBlock(ref uint v0, ref uint v1, uint[] key)
        {
            uint sum = 0;
            for (int i = 0; i < ROUNDS; i++)
            {
                v0 += (((v1 << 4) ^ (v1 >> 5)) + v1) ^ (sum + key[sum & 3]);
                sum += DELTA;
                v1 += (((v0 << 4) ^ (v0 >> 5)) + v0) ^ (sum + key[(sum >> 11) & 3]);
            }
        }
        private static void DecryptBlock(ref uint v0, ref uint v1, uint[] key)
        {
            uint sum = DELTA <<5;
            for (int i = 0; i < ROUNDS; i++)
            {
                v1 -= (((v0 << 4) ^ (v0 >> 5)) + v0) ^ (sum + key[(sum >> 11) & 3]);
                sum -= DELTA;
                v0 -= (((v1 << 4) ^ (v1 >> 5)) + v1) ^ (sum + key[sum & 3]);
            }
        }
    }
}