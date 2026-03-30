namespace ZastitaAPI.Algorithms
{
    public class A51
    {
        private int x, y, z;

        private const int X_REGISTER = 19;
        private const int Y_REGISTER = 22;
        private const int Z_REGISTER = 23;

        private const int X_MAJORITY_VOTE = 8;
        private const int Y_MAJORITY_VOTE = 10;
        private const int Z_VAJORITY_VOTE = 10;

        private const int X_BIT_T = (1 << 13) | (1 << 16) | (1 << 17) | (1 << 18);
        private const int Y_BIT_T = (1 << 20) | (1 << 21);
        private const int Z_BIT_T = (1 << 7) | (1 << 20) | (1 << 21) | (1 << 22);

       public void Initialize(byte[] key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            
            x = y = z = 0;
            
            int keyBitIndex = 0;

            for (int i = 0; i < 19; i++)
            {
                if (GetKeyBit(key, keyBitIndex++))
                    x |= (1 << i); 
            }

            for (int i = 0; i < 22; i++)
            {
                if (GetKeyBit(key, keyBitIndex++))
                    y |= (1 << i);
            }

            for (int i = 0; i < 23; i++)
            {
                if (GetKeyBit(key, keyBitIndex++))
                    z |= (1 << i);
            }

        }

        private bool GetKeyBit(byte[] key, int totalBitIndex)
        {
            int byteIndex = totalBitIndex / 8;
            int bitInByte = totalBitIndex % 8;

            if (byteIndex >= key.Length) return false;
            return (key[byteIndex] & (1 << bitInByte)) != 0;
        }
        private static int GetBit(int reg, int bit) => (reg >> bit) & 1;

        private static int ClockRegister(int reg, int length, int t)
        {
            int feedback = 0;
            int tmp = reg & t;
            while (tmp != 0)
            {
                feedback ^= tmp & 1;
                tmp >>= 1;
            }

            reg = ((reg << 1) | feedback) & ((1 << length) - 1);
            return reg;
        }

        private int Majority()
        {
            int b1 = GetBit(x, X_MAJORITY_VOTE);
            int b2 = GetBit(y, Y_MAJORITY_VOTE);
            int b3 = GetBit(z, Z_VAJORITY_VOTE);
            return (b1 & b2) | (b1 & b3) | (b2 & b3);
        }

        private void Clock(bool forceAll)
        {
            int maj = Majority();

            if (forceAll || GetBit(x, X_MAJORITY_VOTE) == maj)
                x = ClockRegister(x, X_REGISTER, X_BIT_T);

            if (forceAll || GetBit(y, Y_MAJORITY_VOTE) == maj)
                y = ClockRegister(y, Y_REGISTER, Y_BIT_T);

            if (forceAll || GetBit(z, Z_VAJORITY_VOTE) == maj)
                z = ClockRegister(z, Z_REGISTER, Z_BIT_T);
        }

        private int GetOutputBit()
        {
            return GetBit(x, X_REGISTER - 1)
                 ^ GetBit(y, Y_REGISTER - 1)
                 ^ GetBit(z, Z_REGISTER - 1);
        }

        private byte[] Process(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            var output = new byte[data.Length];

            for (int i = 0; i < data.Length; i++)
            {
                byte ks = 0;
                for (int bit = 0; bit < 8; bit++)
                {
                    Clock(false);
                    int outBit = GetOutputBit();
                    ks |= (byte)(outBit << bit);
                }
                output[i] = (byte)(data[i] ^ ks);
            }

            return output;
        }

        public byte[] Encrypt(byte[] plaintext, byte[] key)
        {
            Initialize(key);
            return Process(plaintext);
        }

        public byte[] Decrypt(byte[] ciphertext, byte[] key)
        {
            Initialize(key);
            return Process(ciphertext);
        }
    }
}