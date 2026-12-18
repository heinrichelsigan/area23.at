using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;

namespace Area23.At.Framework.Library.Crypt.Cipher
{

    public class ParamStruct
    {
        public byte[] keyBytes = new byte[32];
        public byte[] ivBytes = new byte[32];
        public KeyParameter keyParameter;
        public ParametersWithIV keyIvParameter;

        public ICipherParameters CipherParameters { get; set; }

        /// <summary>
        /// parameterless standard ctor default
        /// </summary>
        public ParamStruct()
        {
            keyBytes = new byte[0];
            ivBytes = new byte[0];
            keyParameter = null;
            keyIvParameter = null;
            CipherParameters = null;
        }

        public ParamStruct(byte[] keyed) : this()
        {
            keyBytes = keyed;
            keyParameter = new KeyParameter(keyBytes);
            CipherParameters = keyParameter;
        }

        public ParamStruct(byte[] keyed, byte[] hashed) : this()
        {
            keyBytes = keyed;
            ivBytes = hashed;
            keyParameter = new KeyParameter(keyBytes);
            CipherParameters = keyParameter;
            if (ivBytes != null && ivBytes.Length > 0)
            {
                keyIvParameter = new ParametersWithIV(keyParameter, ivBytes);
                CipherParameters = keyIvParameter;
            }
        }

        public ParamStruct(byte[] keyed, int keyLen, byte[] hashed, int ivLen) : this()
        {
            keyBytes = keyed;
            if (keyLen > 0 && keyLen < keyBytes.Length)
                keyBytes = keyed.StretchCutToLength(keyLen);
            ivBytes = hashed;
            if (ivLen > 0 && ivLen < ivBytes.Length)
                ivBytes = hashed.StretchCutToLength(ivLen);

            keyParameter = new KeyParameter(keyBytes);
            CipherParameters = keyParameter;
            if (ivBytes != null && ivBytes.Length > 0)
            {
                keyIvParameter = new ParametersWithIV(keyParameter, ivBytes);
                CipherParameters = keyIvParameter;
            }

        }

    }
    
}
