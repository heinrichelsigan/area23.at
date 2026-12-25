using Area23.At.Framework.Library.Static;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Area23.At.Framework.Library.Crypt.Cipher.Aead
{

    /// <summary>
    /// CipherEnum maps BlockCipher algorithms <see cref="Org.BouncyCastle.Crypto.IBlockCipher"/>
    /// </summary>
    [Serializable]
    [DefaultValue("AesCcm")]
    public enum AeadCipherEnum : byte
    {

        // AEADCipher
        AesCcm = 0x28,
        AesGcm = 0x29,
        Ascon = 0x2a,
        AsconAead128 = 0x2c,
        ChachaPoly = 0x2b,

        // None = 0xff

    }

    /// <summary>
    /// Extensions methods for <see cref="AeadCipherEnum"/>
    /// </summary>
    public static class AeadCipherEnumExtensions
    {
        public static readonly string CipherExtensionString = "MGnYP";

        public static AeadCipherEnum[] GetCipherTypes(bool symmetricOnly = true)
        {
            List<AeadCipherEnum> list = new List<AeadCipherEnum>();
            foreach (string encName in Enum.GetNames(typeof(AeadCipherEnum)))
            {
                AeadCipherEnum cipherAlgo = (AeadCipherEnum)Enum.Parse(typeof(AeadCipherEnum), encName);
                list.Add(cipherAlgo);
            }

            return list.ToArray();
        }

        public static Dictionary<byte, AeadCipherEnum> ByteCipherDict
        {
            get
            {
                Dictionary<byte, AeadCipherEnum> hexCipherDict = new Dictionary<byte, AeadCipherEnum>();
                foreach (AeadCipherEnum cipher in AeadCipherEnumExtensions.GetCipherTypes())
                    hexCipherDict.Add((byte)((int)cipher % GetCipherTypes().Length), cipher);
                return hexCipherDict;
            }

        }

        /// <summary>
        /// GetCipherChar extensions method for Enum <see cref="CipherEnum"/>
        /// gets a character for each Cipher Algorithm, that is used here
        /// "MGnYP"
        /// </summary>
        /// <param name="cipher">this <see cref="CipherEnum"/> extension</param>
        /// <returns>a <see cref="char"/>, that is a short name for the encryption</returns>
        public static char GetCipherChar(this AeadCipherEnum cipher)
        {
            switch (cipher)
            {
                case AeadCipherEnum.AesCcm: return 'M';
                case AeadCipherEnum.AesGcm: return 'G';
                case AeadCipherEnum.Ascon: return 'n';
                case AeadCipherEnum.AsconAead128: return 'Y';
                case AeadCipherEnum.ChachaPoly: return 'P';


                // case CipherEnum.DH: return '-';

                default: break;
            }

            return 'M';
        }

        public static string PrintCipherType(this AeadCipherEnum cipher)
        {
            string s = cipher.ToString("x:2") + " " + cipher.GetCipherChar() + "\t" + cipher.ToString();
            return s;
        }


        /// <summary>
        /// parses pipe semicolon separated pipe string to CipherList
        /// </summary>
        /// <param name="pipeText">semicolon separated pipe string to CipherList </param>
        /// <returns><see cref="T:AeadCipherEnum[]"/> array of ciphers for the pipe</returns>
        public static AeadCipherEnum[] ParsePipeText(string pipeText)
        {
            AeadCipherEnum cipher = AeadCipherEnum.AesCcm;
            List<AeadCipherEnum> cipherList = new List<AeadCipherEnum>();
            pipeText = pipeText ?? "";

            int pipeCnt = 0;
            string[] algos = pipeText.Split(Constants.COOL_CRYPT_SPLIT.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            foreach (string algo in algos)
            {
                if (Enum.TryParse<AeadCipherEnum>(algo, out cipher))
                {
                    cipherList.Add(cipher);
                    if ((++pipeCnt) >= Constants.PIPE_MAX_LEN)
                        break;
                }

            }

            return cipherList.ToArray();
        }


        public static AeadCipherEnum[] FromString(string pipeText)
        {
            AeadCipherPipe cp = new AeadCipherPipe(pipeText);
            return cp.InPipe;
        }

    }

}
