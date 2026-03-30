using System;

namespace ZastitaAPI.Algorithms
{
    public class OFBMode
    {
        private const int BLOCK_SIZE = 8; 
        private const int KEY_SIZE = 16;

        public byte[] Encrypt(byte[] plaintext, byte[] key, byte[] IV)
        {
            if (plaintext == null) throw new ArgumentNullException(nameof(plaintext));
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (IV == null) throw new ArgumentNullException(nameof(IV));

            if (key.Length != KEY_SIZE)
                throw new ArgumentException("XTEA-OFB ključ mora biti 16B.");
            if (IV.Length != BLOCK_SIZE)
                throw new ArgumentException("IV mora biti 8B.");

            byte[] cyphertext = new byte[plaintext.Length];
            byte[] feedback = new byte[BLOCK_SIZE];
            Buffer.BlockCopy(IV, 0, feedback, 0, BLOCK_SIZE);

            XTEA xtea = new XTEA(); 

            int offset = 0;
            while (offset < plaintext.Length)
            {
                byte[] keystream = xtea.Encrypt(feedback, key);

                Buffer.BlockCopy(keystream, 0, feedback, 0, BLOCK_SIZE); 

                int block = Math.Min(BLOCK_SIZE, plaintext.Length - offset);
                for (int i = 0; i < block; i++)
                {
                    cyphertext[offset + i] = (byte)(plaintext[offset + i] ^ feedback[i]); 
                }

                offset += BLOCK_SIZE;
            }

            return cyphertext;
        }

        public byte[] Decrypt(byte[] data, byte[] key, byte[] iv)
        {
            return Encrypt(data, key, iv);
        }
    }
}