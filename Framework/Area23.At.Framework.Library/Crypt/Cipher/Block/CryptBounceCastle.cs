using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Paddings;
using Org.BouncyCastle.Crypto.Parameters;
using System;

namespace Area23.At.Framework.Library.Crypt.Cipher.Block
{

    /// <summary>
    /// Generic CryptBounceCastle Encryption / Decryption class
    /// supports <see cref="CamelliaEngine"/>, <see cref="Gost28147Engine"/>, <see cref="RC2Engine"/>,
    /// <see cref="RC532Engine"/>, <see cref="RC6Engine"/>, <see cref="RijndaelEngine">RijndaelEngine is standard AES</see>, 
    /// <see cref="SkipjackEngine"/>, <see cref="TeaEngine"/>, <see cref="TnepresEngine"/>,
    /// <see cref="XteaEngine"/>, ... and many more
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <listheader>code changes</listheader>
    /// <item>
    /// 2026-02-11 alert-fix-13 changed mode from "ECB" to "CFB"     
    /// Reason: Git security scans
    /// consequences: no more fully deterministic math bijective proper symmertric cipher en-/decryption in pipe
    /// fixed attacks: not so easy REPLY attacks with binary format header and heuristic key collection
    /// </item>
    /// <item>
    /// 2026-mm-dd [enter pull request name here] [enter what you did here]
    /// Reason: [enter a senseful reason]
    /// consequences: [describe most impactful consequences of bugfix or code change request]
    /// fixed [vulnerability, code smell]: [Describe understandable precise in 1-2 setences]
    /// </item>
    /// </list>
    /// </remarks>
    public class CryptBounceCastle
    {

        #region fields

        private string privateKey = string.Empty;

        private string privateHash = string.Empty;

        private byte[] tmpIv;
        private byte[] tmpKey;

        #endregion fields

        #region properties

        internal byte[] Key { get; private set; }
        internal byte[] Iv { get; private set; }

        /// <summary>
        /// Block Size
        /// </summary>
        public int Size { get; private set; }

        /// <summary>
        /// KeyLen byte[KeyLen] of Key and Iv
        /// </summary>
        public int KeyLen { get; private set; }

        public int IvLen { get; private set; }

        /// <summary>
        /// Base symmetric key block cipher interface, contains at runtime block cipher instance to constructor
        /// </summary>
        public IBlockCipher CryptoBlockCipher { get; private set; }

        /// <summary>
        /// IBlockCipherPadding BlockCipherPadding mode
        /// </summary>
        public IBlockCipherPadding CryptoBlockCipherPadding { get; private set; }

        internal BufferedBlockCipher BufBlockCiffre { get; private set; }

        internal PaddedBufferedBlockCipher PadBufBlockCiph { get; private set; }

        /// <summary>
        /// Valid modes are currently "CBC", "ECB", "CFB", "CCM", "CTS", "EAX", "GOFB"
        /// <see cref="Org.BouncyCastle.Crypto.Modes"/> for crypto modes details.
        /// </summary>
        public string Mode { get; private set; }

        public CipherMode2 CMode { get; private set; }

        ICipherParameters CipherParameters;

        #endregion properties

        #region ctor_init_gen

        /// <summary>
        /// parameterless default constructor
        /// </summary>
        public CryptBounceCastle()
        {
            CryptoBlockCipher = null;
            CryptoBlockCipherPadding = null;
            KeyLen = 32;
            IvLen = 32;
            Size = 256;
            Mode = "ECB";
            CMode = CipherMode2.ECB;

            InitKeys();
        }

        /// <summary>
        /// CryptBounceCastle constructor with <see cref="CryptParams"/> as argument
        /// set <see cref="ICipherParameters">CipherParameters</see>
        /// and <see cref="IBlockCipher">CryptoBlockCipher</see>
        /// </summary>
        /// <param name="cryptParams"><see cref="CryptParams"/></param>
        public CryptBounceCastle(CryptParams cparams)
        {
            int ssize = cparams.Size;
            switch (cparams.Cipher)
            {
                case CipherEnum.Aes:
                    CipherParameters = cparams.SetCipherParameters(true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.AesEngine();
                    break;
                case CipherEnum.AesLight:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 32, 32, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.AesLightEngine();
                    break;
                // case CipherEnum.AesNet: // TODO: Implement interface IBlockCipher in AesNet                    
                //      CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.AesEngine();
                //      break;
                case CipherEnum.Aria:
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(256, 32, 32, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.AriaEngine();
                    break;
                case CipherEnum.BlowFish:
                    ssize = 64;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 8, 8, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.BlowfishEngine();
                    break;
                case CipherEnum.Fish2:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.TwofishEngine();
                    break;
                case CipherEnum.Fish3:
                    ssize = 512;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 64, 32, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.ThreefishEngine(ssize);
                    break;
                case CipherEnum.Camellia:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.CamelliaEngine();
                    break;
                case CipherEnum.CamelliaLight:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.CamelliaLightEngine();
                    break;
                case CipherEnum.Cast5:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.Cast5Engine();
                    break;
                case CipherEnum.Cast6:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 32, 32, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.Cast6Engine();
                    break;
                case CipherEnum.Des:
                    ssize = 64;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 8, 8, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.DesEngine();
                    break;
                case CipherEnum.Des3:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 8, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.DesEdeEngine();
                    break;
                // case CipherEnum.Des3Net: // TODO: implement IBlockCipher in Des3Net
                //  CipherParameters = cparams.SetBlockSizeKeyIvLen(128, 16, 8);
                //  ryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.DesEdeEngine();
                //  break;
                case CipherEnum.Dstu7624:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.Dstu7624Engine(ssize);
                    break;
                case CipherEnum.Gost28147:
                    ssize = 256;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 32, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.Gost28147Engine();
                    break;
                case CipherEnum.Idea:
                    CipherParameters = cparams.SetCipherParameters(true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.IdeaEngine();
                    break;
                case CipherEnum.Noekeon:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.NoekeonEngine();
                    break;
                case CipherEnum.RC2:
                    ssize = 256;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 32, 32, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.RC2Engine();
                    break;
                case CipherEnum.RC532:
                    CipherParameters = cparams.SetCipherParameters(true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.RC532Engine();
                    break;
                case CipherEnum.RC564:
                    ssize = 64;
                    CipherParameters = cparams.SetCipherParameters(true);
                    byte[] keyd = ((KeyParameter)CipherParameters).GetKey();
                    RC5Parameters rcParams = new RC5Parameters(keyd, 2);
                    CipherParameters = rcParams;
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.RC564Engine();
                    break;
                case CipherEnum.RC6:
                    CipherParameters = cparams.SetCipherParameters(true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.RC6Engine();
                    break;
                case CipherEnum.Rijndael:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.RijndaelEngine();
                    break;
                case CipherEnum.Seed:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.SeedEngine();
                    break;
                case CipherEnum.Serpent:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.SerpentEngine();
                    break;
                case CipherEnum.SM4:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.SM4Engine();
                    break;
                case CipherEnum.SkipJack:
                    CipherParameters = cparams.SetCipherParameters(true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.SkipjackEngine();
                    break;
                case CipherEnum.Tea:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.TeaEngine();
                    break;
                case CipherEnum.Tnepres:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 32, 32, false);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.TnepresEngine();
                    break;
                case CipherEnum.XTea:
                    ssize = 128;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 16, 16, true);
                    CryptoBlockCipher = new Org.BouncyCastle.Crypto.Engines.XteaEngine();
                    break;
                // case CipherEnum.ZenMatrix:
                //     CipherParameters = cparams.SetBlockSizeKeyIvLen(16, 16, 16);
                //     CryptoBlockCipher = new ZenMatrix(Size);
                //     break;
                // case CipherEnum.ZenMatrix2:
                //     // throw new NotImplementedException("ZenMatrix2 IBlockCipher interface not implemented");)
                //     CipherParameters = cparams.SetBlockSizeKeyIvLen(256, 256, 256);
                //     CryptoBlockCipher = new ZenMatrix2();
                //     break;
                default:
                    CipherParameters = cparams.SetCipherParameters(true);
                    CryptoBlockCipher = new AesEngine();
                    break;
            }

            if (cparams.Cipher == CipherEnum.Fish3)
                Size = ssize;
            else
                Size = Math.Min(ssize, CryptoBlockCipher.GetBlockSize());
        }



        /// <summary>
        /// Generic CryptBounceCastle constructor
        /// </summary>
        /// <param name="cparams">parameters to crypt</param>
        /// <param name="init">init <see cref="CryptBounceCastle"/> first time with a new key</param>
        public CryptBounceCastle(CryptParams cparams, bool init = true) : this(cparams)
        {
            if (CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64")
                CryptoBlockCipher = new RC564Engine();
            CryptoBlockCipherPadding = new ZeroBytePadding();
            KeyLen = cparams.KeyLen;
            IvLen = cparams.IvLen;
            Size = Math.Min(cparams.Size, CryptoBlockCipher.GetBlockSize());
            CMode = cparams.CMode2;

            if (init)
            {
                InitKeys();

                if (string.IsNullOrEmpty(cparams.Key))
                    throw new ArgumentNullException("cparams.Key");

                privateKey = cparams.Key;
                privateHash = string.IsNullOrEmpty(cparams.Hash) ? "" : cparams.Hash;

                tmpKey = System.Text.Encoding.UTF8.GetBytes(privateKey);
                tmpIv = System.Text.Encoding.UTF8.GetBytes(privateHash);

                int minKeyLen = KeyLen < tmpKey.Length ? KeyLen : tmpKey.Length;
                int minIvLen = IvLen < tmpIv.Length ? IvLen : tmpIv.Length;

                Array.Copy(tmpKey, Key, minKeyLen);
                Array.Copy(tmpIv, Iv, minIvLen);
            }
            else
            {
                if (tmpKey == null || tmpIv == null || tmpKey.Length <= 1 || tmpIv.Length <= 1)
                {
                    tmpKey = new byte[KeyLen];
                    tmpIv = new byte[KeyLen];
                    Array.Copy(Iv, tmpIv, KeyLen);
                    Array.Copy(Key, tmpKey, KeyLen);
                }
            }
        }

        #endregion ctor_init_gen

        protected void InitKeys()
        {
            privateKey = string.Empty;
            privateHash = string.Empty;
            tmpKey = new byte[KeyLen];
            tmpIv = new byte[IvLen];

            Key = new byte[KeyLen];
            Iv = new byte[IvLen];
            //for (int i = 0; i < KeyLen; i++)
            //{
            //    tmpKey[i] = 0;
            //    Key[i] = 0;
            //    if (i < IvLen)
            //    {
            //        Iv[i] = 0;
            //        tmpIv[i] = 0;
            //    }
            //}
        }


        /// <summary>
        /// GetUserKeyBytes gets symetric chiffer private byte[KeyLen] encryption / decryption key
        /// </summary>
        /// <param name="secretKey">user secret key, default email address</param>
        /// <param name="secretHash">user host ip address</param>
        /// <returns>Array of byte with length KeyLen</returns>
        internal byte[] GetUserKeyBytes(string secretKey, string secretHash)
        {
            if (!string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException(secretKey);

            privateKey = secretKey;
            privateHash = string.IsNullOrEmpty(secretHash) ? "" : secretHash;

            tmpKey = new byte[KeyLen];
            tmpIv = new byte[IvLen];
            for (int i = 0; i < KeyLen; i++)
            {
                tmpKey[i] = 0;
                if (i < IvLen)
                    tmpIv[i] = 0;
            }

            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(privateKey);
            Array.Copy(bytes, 0, tmpKey, 0, Math.Min(bytes.Length, KeyLen));

            bytes = System.Text.Encoding.UTF8.GetBytes(privateHash);
            Array.Copy(bytes, 0, tmpIv, 0, Math.Min(bytes.Length, IvLen));

            return tmpKey.TarBytes(tmpIv);
        }

        /// <summary>
        /// can this SymmBlockCipherAlgo key with initialization vector?
        /// </summary>
        /// <returns>true, if it hanldes init with key and initialization vector iv, otherwise false</returns>
        protected bool CanAlgoKeyIV(IBlockCipher cryptoBlockCipher = null)
        {
            if (cryptoBlockCipher == null)
                cryptoBlockCipher = CryptoBlockCipher;
            string algoName = cryptoBlockCipher.AlgorithmName.ToUpper();
            if (algoName.StartsWith("AES", StringComparison.CurrentCultureIgnoreCase) || algoName.StartsWith("RIJNDAEL", StringComparison.CurrentCultureIgnoreCase))
                return false;
            if (algoName.StartsWith("ARIA", StringComparison.CurrentCultureIgnoreCase) || algoName.StartsWith("ASCON", StringComparison.CurrentCultureIgnoreCase))
                return false;
            if (algoName.StartsWith("CAST", StringComparison.CurrentCultureIgnoreCase) || algoName.StartsWith("GOST", StringComparison.CurrentCultureIgnoreCase))
                return false;
            if (algoName.StartsWith("IDEA", StringComparison.CurrentCultureIgnoreCase) || algoName.StartsWith("RC", StringComparison.CurrentCultureIgnoreCase))
                return false;
            if (algoName.StartsWith("SKIPJACK", StringComparison.CurrentCultureIgnoreCase) || algoName.Equals("DESEDE"))
                return false;
            if (algoName.StartsWith("TEA", StringComparison.CurrentCultureIgnoreCase) || algoName.StartsWith("XTEA", StringComparison.CurrentCultureIgnoreCase))
                return false;
            return true;
        }

        #region EncryptDecryptBytes

        /// <summary>
        /// Generic CryptBounceCastle Encrypt member function
        /// difference between out parameter encryptedData and return value, are 2 different encryption methods, but with the same result at the end
        /// </summary>
        /// <param name="plainData">plain data as <see cref="T:byte[]"/></param>
        /// <returns>encrypted data <see cref="T:byte[]">bytes</see></returns>
        public byte[] Encrypt(byte[] plainData)
        {
            // var cipher = CryptoBlockCipher;
            plainData = CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64" ?
                EnDeCodeHelper.GetBytesFromBytes(plainData) : plainData;

            if (Iv.IsNullByteArray())
            {
                CMode = CipherMode2.ECB;
            }
            BufBlockCiffre = (BufferedBlockCipher)BlockCipherBC.SwitchPadBufCiphByCipherMode2(
                                   PadBufBlockCiph, CryptoBlockCipher, CryptoBlockCipherPadding, CMode, Size);
            Mode = CMode.ToString();


            KeyParameter keyParam = CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64" ?
                new RC5Parameters(Key, 2) : // RC5-64 with 2 rounds key initialization
                new KeyParameter(Key);      // default KeyParameter
            ICipherParameters keyParamIV = new ParametersWithIV(keyParam, Iv);  // KeyParameter with init vector

            // cipherMode init with initialization vector only when Mode isn't ECB and Algo is IV init capable
            if (CMode == CipherMode2.ECB || !CanAlgoKeyIV(CryptoBlockCipher))
                BufBlockCiffre.Init(true, keyParam);
            else
            {
                try
                {
                    BufBlockCiffre.Init(true, keyParamIV);
                }
                catch (Exception exInit)
                {
                    Area23Log.LogOriginMsgEx("CryptBounceCastle", $"CryptBounceCastle {BufBlockCiffre.AlgorithmName}: Exceptíon on cipherMode.Init with IV, trying without IV", exInit);
                    BufBlockCiffre.Init(true, keyParam);
                }
            }

            // encryptedData = cipherMode.ProcessBytes(plainData);

            int outputSize = BufBlockCiffre.GetOutputSize(plainData.Length);
            byte[] cipherData = new byte[outputSize];
            int result = BufBlockCiffre.ProcessBytes(plainData, 0, plainData.Length, cipherData, 0);
            BufBlockCiffre.DoFinal(cipherData, result);

            return cipherData;
        }

        /// <summary>
        /// Generic CryptBounceCastle Decrypt member function
        /// difference between out parameter decryptedData and return value, are 2 different decryption methods, but with the same result at the end
        /// </summary>
        /// <param name="cipherData">encrypted <see cref="T:byte[]">bytes</see></param>
        /// <returns>decrypted plain byte[] data</returns>
        public byte[] Decrypt(byte[] cipherData)
        {
            // var cipher = CryptoBlockCipher;
            if (Iv.IsNullByteArray())
            {
                CMode = CipherMode2.ECB;
            }
            BufBlockCiffre = (BufferedBlockCipher)BlockCipherBC.SwitchPadBufCiphByCipherMode2(
                                PadBufBlockCiph, CryptoBlockCipher, CryptoBlockCipherPadding, CMode, Size);
            Mode = CMode.ToString();

            // BufBlockCiffre.Reset()                

            KeyParameter keyParam = CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64" ?
                                        new RC5Parameters(Key, 2) :
                                        new KeyParameter(Key);
            ICipherParameters keyParamIV = new ParametersWithIV(keyParam, Iv);

            // Decrypt with initialization vector only when !ECB + algorithm is IV capable + iv is not null byte array          
            if (CMode == CipherMode2.ECB || !CanAlgoKeyIV(CryptoBlockCipher))
                BufBlockCiffre.Init(false, keyParam);
            else
            {
                try
                {
                    BufBlockCiffre.Init(false, keyParamIV);
                }
                catch (Exception exInit)
                {
                    Area23Log.LogOriginMsgEx("CryptBounceCastle", $"CryptBounceCastle {BufBlockCiffre.AlgorithmName}: Exceptíon on cipherMode.Init with IV, trying without IV", exInit);
                    BufBlockCiffre.Init(false, keyParam);
                }
            }

            int outputSize = BufBlockCiffre.GetOutputSize(cipherData.Length);
            byte[] plainData = new byte[outputSize];
            byte[] decryptedData = new byte[outputSize];
            try
            {
                int result = BufBlockCiffre.ProcessBytes(cipherData, 0, cipherData.Length, plainData, 0);
                BufBlockCiffre.DoFinal(plainData, result);
            }
            catch (Exception exDecrypt)
            {
                Area23Log.LogOriginMsgEx("CryptBounceCastle", $"CryptBounceCastle {BufBlockCiffre.AlgorithmName}: Exceptíon on decrypting final block", exDecrypt);
                try
                {
                    plainData = new byte[outputSize];
                    plainData = BufBlockCiffre.ProcessBytes(cipherData, 0, cipherData.Length);
                }
                catch (Exception exDecrypt2)
                {
                    Area23Log.LogOriginMsgEx("CryptBounceCastle", $"CryptBounceCastle {BufBlockCiffre.AlgorithmName}: Exceptíon on 2x decrypting final block", exDecrypt2);
                    plainData = new byte[outputSize];
                    plainData = BufBlockCiffre.ProcessBytes(cipherData);
                }
            }

            return CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64" ?
                EnDeCodeHelper.GetBytesTrimNulls(plainData) : plainData;

            // return plainData;
        }

        #endregion EncryptDecryptBytes

        #region EnDecryptString

        /// <summary>
        /// Generic CryptBounceCastle Encrypt String method
        /// </summary>
        /// <param name="inString">plain string to encrypt</param>
        /// <param name="encodingType">
        /// beware of using <see cref="EncodingType.Uu"/>; 
        /// default <see cref="EncodingType.Base64"/>
        /// </param>
        /// <returns>encoded encrypted string, default base64 encoded</returns>
        public string EncryptString(string inString, EncodingType encodingType = EncodingType.Base64)
        {
            byte[] plainTextData = EnDeCodeHelper.GetBytes(inString);
            byte[] encryptedBytes = Encrypt(plainTextData);
            string encryptedString = EnDeCodeHelper.EncodeBytes(encryptedBytes, encodingType);

            return encryptedString;
        }

        /// <summary>
        /// Generic CryptBounceCastle Decrypt String method
        /// </summary>
        /// <param name="inCryptString">encoded encrypted string, default base64 encoded</param>
        /// <param name="encodingType">
        /// beware of using <see cref="EncodingType.Uu"/>; 
        /// default <see cref="EncodingType.Base64"/>
        /// </param>
        /// <returns>plain text decrypted string</returns>
        public string DecryptString(string inCryptString, EncodingType encodingType = EncodingType.Base64)
        {
            byte[] cipherBytes = EnDeCodeHelper.DecodeText(inCryptString, encodingType);
            byte[] plainData = Decrypt(cipherBytes);
            string plainTextString = EnDeCodeHelper.GetString(plainData).TrimEnd('\0');

            return plainTextString;
        }

        #endregion EnDecryptString

    }

}