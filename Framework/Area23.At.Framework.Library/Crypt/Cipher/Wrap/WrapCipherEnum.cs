using Area23.At.Framework.Library.Static;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Area23.At.Framework.Library.Crypt.Cipher.Wrap
{


    /// <summary>
    /// CipherEnum maps BlockCipher algorithms <see cref="Org.BouncyCastle.Crypto.IBlockCipher"/>
    /// </summary>
    [Serializable]
    [DefaultValue("AesWrapPad")]
    public enum WrapCipherEnum : byte
    {

        // WrapCipher
        Des3Wrap = 0x2d,
        SeedWrap = 0x2e,
        Rfc3394Wrap = 0x2f,

        // several other wrap and few aead ciphers
        CamelliaWrap = 0x33,
        AriaWrapPad = 0x34,
        DstuWrap = 0x35,
        RC2Wrap = 0x36,

        AesWrapPad = 0x37,
        Rfc3211Wrap = 0x38,
        Rfc5649Wrap = 0x39,

        // None = 0xff

    }

    /// <summary>
    /// Extensions methods for <see cref="WrapCipherEnum"/>
    /// </summary>
    public static class WrapCipherEnumExtensions
    {
        public static readonly string CipherExtensionString = "pwWUKkOoxX";


        public static WrapCipherEnum[] GetCipherTypes(bool symmetricOnly = true)
        {
            List<WrapCipherEnum> list = new List<WrapCipherEnum>();
            foreach (string encName in Enum.GetNames(typeof(WrapCipherEnum)))
            {
                WrapCipherEnum cipherAlgo = (WrapCipherEnum)Enum.Parse(typeof(WrapCipherEnum), encName);
                list.Add(cipherAlgo);
            }

            return list.ToArray();
        }

        public static Dictionary<byte, WrapCipherEnum> ByteCipherDict
        {
            get
            {
                Dictionary<byte, WrapCipherEnum> hexCipherDict = new Dictionary<byte, WrapCipherEnum>();
                foreach (WrapCipherEnum cipher in WrapCipherEnumExtensions.GetCipherTypes())
                    hexCipherDict.Add((byte)((int)cipher % GetCipherTypes().Length), cipher);
                return hexCipherDict;

            }

        }

        /// <summary>
        /// GetCipherChar extensions method for Enum <see cref="WrapCipherEnum"/>
        /// gets a character for each Cipher Algorithm, that is used here
        /// "$02456789AaBbCcDdEefFGgHhIiJjLlMNnPRrSsTtUVvWwXxXxZz"
        /// </summary>
        /// <param name="cipher">this <see cref="WrapCipherEnum"/> extension</param>
        /// <returns>a <see cref="char"/>, that is a short name for the encryption</returns>
        public static char GetCipherChar(this WrapCipherEnum cipher)
        {
            switch (cipher)
            {
                case WrapCipherEnum.AesWrapPad: return 'p';
                case WrapCipherEnum.Des3Wrap: return 'w';
                case WrapCipherEnum.SeedWrap: return 'W';
                case WrapCipherEnum.Rfc3394Wrap: return 'U';

                case WrapCipherEnum.CamelliaWrap: return 'K';
                case WrapCipherEnum.AriaWrapPad: return 'k';
                case WrapCipherEnum.DstuWrap: return 'O';
                case WrapCipherEnum.RC2Wrap: return 'o';

                case WrapCipherEnum.Rfc3211Wrap: return 'x';
                case WrapCipherEnum.Rfc5649Wrap: return 'X';

                default: break;
            }

            return 'p';
        }

        public static string PrintCipherType(this WrapCipherEnum cipher)
        {
            string s = cipher.ToString("x:2") + " " + cipher.GetCipherChar() + "\t" + cipher.ToString();
            return s;
        }





        /// <summary>
        /// parses pipe semicolon separated pipe string to CipherList
        /// </summary>
        /// <param name="pipeText">semicolon separated pipe string to CipherList </param>
        /// <returns><see cref="T:CipherEnum[]"/> array of ciphers for the pipe</returns>
        public static WrapCipherEnum[] ParsePipeText(string pipeText)
        {
            WrapCipherEnum cipher = WrapCipherEnum.AesWrapPad;
            List<WrapCipherEnum> cipherList = new List<WrapCipherEnum>();
            pipeText = pipeText ?? "";

            int pipeCnt = 0;
            string[] algos = pipeText.Split(Constants.COOL_CRYPT_SPLIT.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            foreach (string algo in algos)
            {
                if (Enum.TryParse<WrapCipherEnum>(algo, out cipher))
                {
                    cipherList.Add(cipher);
                    if ((++pipeCnt) >= Constants.PIPE_MAX_LEN)
                        break;
                }

            }

            return cipherList.ToArray();
        }



        //public static WrapCipherEnum[] FromString(string pipeText)
        //{
        //    CipherPipe cp = new CipherPipe(pipeText);
        //    return cp.InPipe;
        //}


    }

}
