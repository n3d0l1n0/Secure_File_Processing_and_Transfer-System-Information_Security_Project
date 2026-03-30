using System;
using System.Text;

namespace ZastitaAPI.Algorithms
{
    public class Blake
    {
        private static readonly uint[] IV = {
            0x6A09E667, 0xBB67AE85, 0x3C6EF372, 0xA54FF53A,
            0x510E527F, 0x9B05688C, 0x1F83D9AB, 0x5BE0CD19
        };
        private static readonly byte[,] Permutations = {
            { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
            { 14, 10, 4, 8, 9, 15, 13, 6, 1, 12, 0, 2, 11, 7, 5, 3 },
            { 11, 8, 12, 0, 5, 2, 15, 13, 10, 14, 3, 6, 7, 1, 9, 4 },
            { 7, 9, 3, 1, 13, 12, 11, 14, 2, 6, 5, 10, 4, 0, 15, 8 },
            { 9, 0, 5, 7, 2, 4, 10, 15, 14, 1, 11, 12, 6, 8, 3, 13 },
            { 2, 12, 6, 10, 0, 11, 8, 3, 4, 13, 7, 5, 15, 14, 1, 9 },
            { 12, 5, 1, 15, 14, 13, 4, 10, 0, 7, 6, 3, 9, 2, 8, 11 },
            { 13, 11, 7, 14, 12, 1, 3, 9, 5, 0, 15, 4, 8, 6, 2, 10 },
            { 6, 15, 14, 9, 11, 3, 0, 8, 12, 2, 13, 7, 1, 4, 10, 5 },
            { 10, 2, 8, 4, 7, 6, 1, 5, 15, 11, 9, 14, 3, 12, 13, 0 }
        };

        private uint[] HASH_CHAIN_FINALRESULT = new uint[8];
        private uint[] BIT_COUNTER = new uint[2]; 

        public Blake()
        {
            Initialize();
        }

        private void Initialize()
        {
            Array.Copy(IV, HASH_CHAIN_FINALRESULT, 8);
            Array.Clear(BIT_COUNTER, 0, 2);
        }
        public string Hash(byte[] data)
        {
            Initialize(); 
            int length = data.Length;

            byte[] padded = PadData(data); 

            for (int i = 0; i < padded.Length; i += 64) 
            {
                BIT_COUNTER[0] += 64; 
                Compress(padded, i);
            }

            StringBuilder sb = new StringBuilder();
            foreach (uint val in HASH_CHAIN_FINALRESULT)
            {
                sb.Append(val.ToString("X8"));
            }
            return sb.ToString();
        }

        private byte[] PadData(byte[] data)
        {
            int originalLen = data.Length;
            int paddingLen = 64 - ((originalLen + 8 + 1) % 64);
            if (paddingLen < 0) paddingLen += 64;

            byte[] padded = new byte[originalLen + 1 + paddingLen + 8];
            Array.Copy(data, padded, originalLen);
            padded[originalLen] = 0x80; 

            ulong bitLength = (ulong)originalLen * 8;
            byte[] lenBytes = BitConverter.GetBytes(bitLength);
            if (BitConverter.IsLittleEndian) Array.Reverse(lenBytes);
            Array.Copy(lenBytes, 0, padded, padded.Length - 8, 8);

            return padded;
        }

        private void Compress(byte[] block, int offset)
        {
            uint[] v = new uint[16];
            uint[] message = new uint[16];

            for (int i = 0; i < 16; i++)
            {
                message[i] = BitConverter.ToUInt32(block, offset + i * 4);
                if (BitConverter.IsLittleEndian) message[i] = ReverseBytes(message[i]); 
            }

            Array.Copy(HASH_CHAIN_FINALRESULT, 0, v, 0, 8);
            Array.Copy(IV, 0, v, 8, 4);
            v[12] ^= BIT_COUNTER[0]; v[13] ^= BIT_COUNTER[0]; 
            v[14] ^= BIT_COUNTER[1]; v[15] ^= BIT_COUNTER[1];

            for (int r = 0; r < 14; r++) 
            {
                int sr = r % 10; 
                Mix(v, 0, 4, 8, 12, message[Permutations[sr, 0]], message[Permutations[sr, 1]]);
                Mix(v, 1, 5, 9, 13, message[Permutations[sr, 2]], message[Permutations[sr, 3]]);
                Mix(v, 2, 6, 10, 14, message[Permutations[sr, 4]], message[Permutations[sr, 5]]);
                Mix(v, 3, 7, 11, 15, message[Permutations[sr, 6]], message[Permutations[sr, 7]]);
                Mix(v, 0, 5, 10, 15, message[Permutations[sr, 8]], message[Permutations[sr, 9]]);
                Mix(v, 1, 6, 11, 12, message[Permutations[sr, 10]], message[Permutations[sr, 11]]);
                Mix(v, 2, 7, 8, 13, message[Permutations[sr, 12]], message[Permutations[sr, 13]]);
                Mix(v, 3, 4, 9, 14, message[Permutations[sr, 14]], message[Permutations[sr, 15]]);
            }

            for (int i = 0; i < 8; i++)
            {
                HASH_CHAIN_FINALRESULT[i] ^= v[i] ^ v[i + 8]; 
            }
        }

        private void Mix(uint[] v, int a, int b, int c, int d, uint mx, uint my)
        {
            v[a] = v[a] + v[b] + mx;
            v[d] = Rotate(v[d] ^ v[a], 16);
            v[c] = v[c] + v[d];
            v[b] = Rotate(v[b] ^ v[c], 12);
            v[a] = v[a] + v[b] + my;
            v[d] = Rotate(v[d] ^ v[a], 8);
            v[c] = v[c] + v[d];
            v[b] = Rotate(v[b] ^ v[c], 7);
        }

        private uint Rotate(uint x, int n)
        {
            return (x >> n) | (x << (32 - n));
        }

        private uint ReverseBytes(uint x)
        {
            return ((x & 0x000000FF) << 24) |
                   ((x & 0x0000FF00) << 8) |
                   ((x & 0x00FF0000) >> 8) |
                   ((x & 0xFF000000) >> 24);
        }
    }
}