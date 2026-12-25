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
using System.Drawing;
using System.Security.Cryptography;
using System;

namespace Area23.At.Framework.Library.Crypt.Cipher.Block
{

    /// <summary>
    /// Generic BlockCipherBC BounceCastle Encryption / Decryption class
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
    public class BlockCipherBC : IBlockCipher
    {

        #region fields and properties

        private bool encryption = true, initialised = false;

        private byte[] key = new byte[0], iv = new byte[0];

        /// <summary>
        /// Block Size
        /// </summary>
        public int Size { get; private set; }

        /// <summary>
        /// CipherParameters is used to store <see cref="KeyParameter"/> or <see cref="ICipherBuilderWithKey"/>
        /// </summary>
        internal ICipherParameters CipherParameters { get; private set; }

        /// <summary>
        /// Base symmetric key block cipher interface, contains at runtime block cipher instance to constructor
        /// </summary>
        public IBlockCipher CryptoBlockCipher { get; private set; }

        /// <summary>
        /// BufBlockCiffre is used to imlement several <see cref="CipherMode2"/>
        /// </summary>
        internal BufferedBlockCipher BufBlockCiffre { get; private set; }

        internal PaddedBufferedBlockCipher PadBufBlockCiph { get; private set; }

        /// <summary>
        /// IBlockCipherPadding BlockCipherPadding mode
        /// </summary>
        public IBlockCipherPadding CryptoBlockCipherPadding { get; private set; }

        /// <summary>
        /// Valid modes are currently "CBC", "ECB", "CFB", "CCM", "CTS", "EAX", "GOFB"
        /// <see cref="Org.BouncyCastle.Crypto.Modes"/> for crypto modes details.
        /// </summary>
        public string Mode { get; private set; }

        /// <summary>
        /// CipherMode2
        /// </summary>
        public CipherMode2 CMode { get; private set; }

        #endregion fields and properties

        #region IBlockCipher Interface

        /// <summary>The name of the algorithm this cipher implements.</summary>
        public string AlgorithmName => CryptoBlockCipher.AlgorithmName;

        /// <summary>Initialise the cipher.</summary>
        /// <param name="forEncryption">Initialise for encryption if true, for decryption if false.</param>
        /// <param name="parameters">The key or other data required by the cipher.</param>
        public void Init(bool forEncryption, ICipherParameters parameters)
        {
            if (!(parameters is KeyParameter) && !(parameters is ParametersWithIV) &&
                !(parameters is RC5Parameters))
                throw new ArgumentException("only KeyParameter or ParametersWithIV expected.", "parameters");

            if (parameters is KeyParameter)
            {
                key = ((KeyParameter)parameters).GetKey();
            }

            if (parameters is RC5Parameters)
            {
                key = ((RC5Parameters)parameters).GetKey();
            }


            if (parameters is ParametersWithIV)
            {
                if (((ParametersWithIV)parameters).Parameters is KeyParameter)
                    key = ((KeyParameter)((ParametersWithIV)parameters).Parameters).GetKey();
                iv = ((ParametersWithIV)parameters).GetIV();
            }

            key = (key == null || key.Length == 0) ? new byte[0] : key;
            iv = (iv == null || iv.Length == 0) ? new byte[0] : iv;
            if (key.Length == 0 && iv.Length == 0)
                throw new ArgumentNullException("parameters",
                    "KeyParameter and/or ParametersWithIV contain a null or empty key or iv.");

            CipherParameters = parameters;
            encryption = forEncryption;

            /*
            ICipherParameters keyParam = CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64" ?
                new RC5Parameters(key, 2) : // RC5-64 with 2 rounds key initialization
                new KeyParameter(key);      // default KeyParameter
            ICipherParameters keyParamIV = new ParametersWithIV(keyParam, iv);  // KeyParameter with init vector
            */

            ICipherParameters ciphParams = CipherParameters;
            KeyParameter keyParam = new KeyParameter(key);
            try
            {
                CryptoBlockCipher.Init(forEncryption, ciphParams);
            }
            catch (Exception exInit)
            {
                Area23Log.LogOriginMsgEx("BlockCipherBC",
                    $"BlockCipherBC CryptoBlockCipher {CryptoBlockCipher.AlgorithmName}: Exceptíon on cipherMode.Init with IV, trying without IV",
                    exInit);
                if (CipherParameters is KeyParameter)
                    keyParam = (KeyParameter)CipherParameters;
                if (CipherParameters is ParametersWithIV)
                    keyParam = ((KeyParameter)((ParametersWithIV)CipherParameters).Parameters);
                try
                {
                    CryptoBlockCipher.Init(forEncryption, ((KeyParameter)keyParam));
                }
                catch (Exception exInit2)
                {
                    Area23Log.LogOriginMsgEx("CryptBounceCastle",
                        $"BlockCipherBC CryptoBlockCipher {CryptoBlockCipher.AlgorithmName}: Exceptíon on cipherMode.Init with IV, trying without IV",
                        exInit2);
                }
            }

            if (iv.IsNullByteArray())
            {
                CMode = CipherMode2.ECB;
            }
            PadBufBlockCiph = BlockCipherBC.SwitchPadBufCiphByCipherMode2(PadBufBlockCiph, CryptoBlockCipher, CryptoBlockCipherPadding, CMode, Size);
            BufBlockCiffre = (BufferedBlockCipher)PadBufBlockCiph;
            Mode = CMode.ToString();

            ICipherParameters kCiphParams = CipherParameters;
            // cipherMode init with initialization vector only when Mode isn't ECB and Algo is IV init capable
            if (CMode == CipherMode2.ECB || !CanAlgoKeyIV(CryptoBlockCipher))
            {
                if (CipherParameters is KeyParameter)
                    kCiphParams = (KeyParameter)CipherParameters;
                if (CipherParameters is ParametersWithIV)
                    kCiphParams = ((KeyParameter)((ParametersWithIV)CipherParameters).Parameters);
            }
            // TODO: fix this
            try
            {
                PadBufBlockCiph.Init(forEncryption, CipherParameters);
            }
            catch (Exception exInit)
            {
                Area23Log.LogOriginMsgEx("CryptBounceCastle",
                    $"CryptBounceCastle {PadBufBlockCiph.AlgorithmName}: Exceptíon on cipherMode.Init with IV, trying without IV",
                    exInit);
                if (CipherParameters is KeyParameter)
                    kCiphParams = (KeyParameter)CipherParameters;
                if (CipherParameters is ParametersWithIV)
                    kCiphParams = ((KeyParameter)((ParametersWithIV)CipherParameters).Parameters);
                try
                {
                    PadBufBlockCiph.Init(forEncryption, kCiphParams);
                }
                catch (Exception exInit2)
                {
                    Area23Log.LogOriginMsgEx("CryptBounceCastle",
                        $"BlockCipherBC {PadBufBlockCiph.AlgorithmName}: Exceptíon on cipherMode.Init with IV, trying without IV",
                        exInit2);
                    BufBlockCiffre.Init(forEncryption, kCiphParams);
                }
            }

            initialised = true;
        }

        /// <summary>
        /// Return the block size for this cipher (in bytes).
        /// </summary>
        /// <returns>The block size for this cipher, in bytes.</returns>
        public int GetBlockSize() => CryptoBlockCipher.GetBlockSize();

        /// <summary>Process a block.</summary>
        /// <param name="inBuf">The input buffer.</param>
        /// <param name="inOff">The offset into <paramref>inBuf</paramref> that the input block begins.</param>
        /// <param name="outBuf">The output buffer.</param>
        /// <param name="outOff">The offset into <paramref>outBuf</paramref> to write the output block.</param>
        /// <exception cref="DataLengthException">If input block is wrong size, or outBuf too small.</exception>
        /// <returns>The number of bytes processed and produced.</returns>
        public int ProcessBlock(byte[] inBuf, int inOff, byte[] outBuf, int outOff)
        {
            int len = inBuf.Length + (Size - (inBuf.Length % Size));
            outBuf = new byte[len];
            return CryptoBlockCipher.ProcessBlock(inBuf, inOff, outBuf, outOff);
        }

        
        #endregion IBlockCipher Interface

        #region ctor_init_gen

        /// <summary>
        /// parameterless default constructor
        /// </summary>
        public BlockCipherBC()
        {
            CryptoBlockCipher = null;
            CryptoBlockCipherPadding = null;
            CipherParameters = null;
            Size = 256;
            CMode = CipherMode2.ECB;
            Mode = CMode.ToString();
        }

        /// <summary>
        /// BlockCipherBC constructor with <see cref="CryptParams"/> as argument
        /// set <see cref="ICipherParameters">CipherParameters</see>
        /// and <see cref="IBlockCipher">CryptoBlockCipher</see>
        /// </summary>
        /// <param name="cryptParams"><see cref="CryptParams"/></param>
        public BlockCipherBC(CryptParams cparams)
        {
            int ssize = cparams.Size;
            switch (cparams.Cipher)
            {
                case CipherEnum.Aes:
                    ssize = 256;
                    CipherParameters = cparams.SetBlockSizeKeyIvLen(ssize, 32, 32, true);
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
        /// Generic BlockCipherBC constructor
        /// </summary>
        /// <param name="cparams">parameters to crypt</param>
        /// <param name="init">init <see cref="BlockCipherBC"/> first time with a new key</param>
        public BlockCipherBC(CryptParams cparams, bool init = true) : this(cparams)
        {
            if (CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64")
                CryptoBlockCipher = new RC564Engine();
            CryptoBlockCipherPadding = new ZeroBytePadding();
            CMode = cparams.CMode2;
            Mode = CMode.ToString();

            Init(init, CipherParameters);
        }

        #endregion ctor_init_gen


        /*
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
        */

        /// <summary>
        /// SwitchPadBufCiphByCipherMode2 switches <see cref="PaddedBufferedBlockCipher"/> by <see cref="CipherMode2"/>
        /// </summary>
        /// <param name="padBufCiph"><see cref="PaddedBufferedBlockCipher"/></param>
        /// <param name="blockCiph"><see cref="IBlockCipher"/></param>
        /// <param name="blockPad"><see cref="IBlockCipherPadding"/></param>
        /// <param name="cMode2"><see cref="CipherMode2"/></param>
        /// <param name="bsize">block size</param>
        /// <returns><see cref="PaddedBufferedBlockCipher"/></returns>
        public static PaddedBufferedBlockCipher SwitchPadBufCiphByCipherMode2(
            PaddedBufferedBlockCipher padBufCiph,
            IBlockCipher blockCiph,
            IBlockCipherPadding blockPad,
            CipherMode2 cMode2,
            int bsize)
        {
            switch (cMode2)
            {
                case CipherMode2.CBC:
                    padBufCiph = new PaddedBufferedBlockCipher(new CbcBlockCipher(blockCiph), blockPad);
                    break;
                case CipherMode2.CFB:
                    padBufCiph = new PaddedBufferedBlockCipher(new CfbBlockCipher(blockCiph, bsize), blockPad);
                    break;
                case CipherMode2.CCM:
                    CcmBlockCipher ccmCiph = new CcmBlockCipher(blockCiph);
                    padBufCiph = new PaddedBufferedBlockCipher((IBlockCipher)ccmCiph, blockPad);
                    break;
                case CipherMode2.CTS:
                    CtsBlockCipher ctsCiph = new CtsBlockCipher(blockCiph);
                    padBufCiph = new PaddedBufferedBlockCipher((IBlockCipher)ctsCiph, blockPad);
                    break;
                case CipherMode2.EAX:
                    EaxBlockCipher eaxCiph = new EaxBlockCipher(blockCiph);
                    padBufCiph = new PaddedBufferedBlockCipher((IBlockCipher)eaxCiph, blockPad);
                    break;
                case CipherMode2.GOFB:
                    GOfbBlockCipher gOfbCiph = new GOfbBlockCipher(blockCiph);
                    padBufCiph = new PaddedBufferedBlockCipher((IBlockCipher)gOfbCiph, blockPad);
                    break;
                case CipherMode2.ECB:
                default:
                    padBufCiph = new PaddedBufferedBlockCipher(new EcbBlockCipher(blockCiph), blockPad);
                    break;
            }
            return padBufCiph;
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
            plainData = CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64" ?
                EnDeCodeHelper.GetBytesFromBytes(plainData, 6, true) : plainData;

            int result = 0;
            int outputSize = PadBufBlockCiph.GetOutputSize(plainData.Length);
            byte[] cipherData = new byte[outputSize];
            try
            {
                result = PadBufBlockCiph.ProcessBytes(plainData, 0, plainData.Length, cipherData, 0);
                PadBufBlockCiph.DoFinal(cipherData, result);
            }
            catch (Exception exEncrypt)
            {
                Area23Log.LogOriginMsgEx("BlockCipherBC",
                    $"{PadBufBlockCiph.AlgorithmName}: Exceptíon on encrypt", exEncrypt, 2);
                try
                {
                    cipherData = new byte[outputSize];
                    cipherData = PadBufBlockCiph.ProcessBytes(plainData, 0, plainData.Length);
                }
                catch (Exception exEncrypt2)
                {
                    Area23Log.LogOriginMsgEx("BlockCipherBC",
                        $"{BufBlockCiffre.AlgorithmName}: Exceptíon on encrypt", exEncrypt2, 2);
                    throw new CException($"{BufBlockCiffre.AlgorithmName}: Exceptíon on encrypt",
                        exEncrypt2);

                }
            }

            return cipherData;
        }

        /// <summary>
        /// Generic BlockCipherBC Decrypt member function
        /// difference between out parameter decryptedData and return value, are 2 different decryption methods, but with the same result at the end
        /// </summary>
        /// <param name="cipherData">encrypted <see cref="T:byte[]">bytes</see></param>
        /// <returns>decrypted plain byte[] data</returns>
        public byte[] Decrypt(byte[] cipherData)
        {
            int outputSize = PadBufBlockCiph.GetOutputSize(cipherData.Length);
            byte[] plainData = new byte[outputSize];
            int result = 0, endDetla = 0;
            int finalSize = outputSize;

            byte[] decryptedData = new byte[outputSize];
            try
            {
                result = PadBufBlockCiph.ProcessBytes(cipherData, 0, cipherData.Length, plainData, 0);
                endDetla = PadBufBlockCiph.DoFinal(plainData, result);
            }
            catch (Exception exDecrypt)
            {
                Area23Log.LogOriginMsgEx("BlockCipherBC",
                    $"BlockCipherBC {PadBufBlockCiph.AlgorithmName}: Exceptíon on decrypt", exDecrypt);
                try
                {
                    plainData = new byte[outputSize];
                    plainData = PadBufBlockCiph.ProcessBytes(cipherData, 0, cipherData.Length);
                    endDetla = 0;
                }
                catch (Exception exDecrypt2)
                {
                    Area23Log.LogOriginMsgEx("BlockCipherBC",
                        $"CryptBounceCastle {PadBufBlockCiph.AlgorithmName}: Exceptíon on 2x decrypting", exDecrypt2);
                    plainData = new byte[outputSize];
                    throw new CException($"BlockCipherBC {PadBufBlockCiph.AlgorithmName}: Exceptíon on 2x decrypting",
                        exDecrypt2);
                }
            }
            finalSize = result + endDetla;


            return CryptoBlockCipher.AlgorithmName == "RC564" || CryptoBlockCipher.AlgorithmName == "RC5-64"
                ? EnDeCodeHelper.GetBytesTrimNulls(plainData)
                : plainData.StretchCutToLength(finalSize);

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

