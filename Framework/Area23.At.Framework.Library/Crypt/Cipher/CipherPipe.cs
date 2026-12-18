using Area23.At.Framework.Library.Cqr;
using Area23.At.Framework.Library.Crypt.Cipher.Stream;
using Area23.At.Framework.Library.Crypt.Cipher.Symmetric;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Static;
using Area23.At.Framework.Library.Zfx;
using Newtonsoft.Json;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Utilities;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Documents;

namespace Area23.At.Framework.Library.Crypt.Cipher
{

    /// <summary>
    /// Provides a simple crypt pipe for <see cref="CipherEnum"/>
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
    public class CipherPipe
    {

        #region fields and properties

        protected internal string cipherKey = "", cipherHash = "";
        protected internal ZipType zType = ZipType.None;
        protected internal CipherEnum[] inPipe;
        protected internal EncodingType encodeType = EncodingType.Base64;
        protected internal KeyHash kHash = KeyHash.Hex;
        protected internal bool includeStremCiphers = false;
        // private readonly string pipeString;

        /// <summary>
        /// ZType is current <see cref="ZipType"/>
        /// </summary>
        public virtual ZipType ZType { get => zType; set => zType = value; }

        /// <summary>
        /// Current <see cref="EncodeType"/> 
        /// </summary>
        public virtual EncodingType EncodeType { get => encodeType; set => encodeType = value; }

        /// <summary>
        /// KHash is <see cref="KeyHash"/>
        /// </summary>
        public virtual KeyHash KHash { get => kHash; set => kHash = value; }

        /// <summary>
        /// InPipe is current encryption pipe
        /// </summary>
        public virtual CipherEnum[] InPipe { get => inPipe; set => inPipe = value; }

        /// <summary>
        /// OutPipe will always be generated from <see cref="InPipe"/>
        /// </summary>
        public virtual CipherEnum[] OutPipe { get => inPipe.ToList().Reverse<CipherEnum>().ToArray(); }

        public virtual CipherMode2 CMode2 { get; set; } = CipherMode2.CFB;

        public virtual CipherMode CMode { get => CMode2.ToCipherMode(); set => CMode2 = value.FromCipherMode(); }

        /// <summary>
        /// PipeString will always be generated on the fly from <see cref="InPipe"/>
        /// </summary>
        public virtual string PipeString
        {
            get
            {
                string pipeString = "";
                foreach (CipherEnum cipher in inPipe)
                    pipeString += cipher.GetCipherChar();
                return pipeString;
            }
        }

        public virtual string PipeFullExtension
        {
            get
            {
                string miniPipe = (InPipe == null || InPipe.Length == 0) ? "" : "." + PipeString;
                string miniPipeExt = (kHash.GetExtension() + zType.GetZipTypeExtension() + miniPipe + encodeType.GetEnCodingExtension());
                return miniPipeExt;
            }
        }

        public virtual string CipherBytesString
        {
            get
            {
                string byteString = "";
                int ii = 0;
                foreach (byte b in PipeCipherBytes)
                {
                    byteString += ((++ii) > 1) ? ":" : "";
                    byteString += String.Format("{0:x2}", b);
                }

                return byteString;
            }
        }

        public virtual byte[] PipeCipherBytes
        {  
            get
            {
                byte[] hexBytes = new byte[8];
                for (int wc = 0; wc  < InPipe.Length; wc++)
                {
                    hexBytes[wc] = (byte)(InPipe[wc]);                   
                }
                return hexBytes.FillWithZeros(8);
            } 
        }

#if STAGE_DICT_PIPE_DBG
            public Dictionary<CipherEnum, byte[]> stageDictionary = new Dictionary<CipherEnum, byte[]>();

            public string HexStages
            {
                get
                {
                    string hexOut = string.Empty;
                    foreach (var stage in stageDictionary)
                    {
                        hexOut += stage.Key.ToString() + "\r\n" + Hex16.ToHex16(stage.Value) + "\r\n";
                    }

                    return hexOut;
                }
            }
#endif

        #endregion fields and properties


        #region ctor CipherPipe

        /// <summary>
        /// parameterless default constructor for <see cref="CipherPipe"/>
        /// </summary>
        public CipherPipe()
        {
            cipherKey = ""; //
            cipherHash = "";
            inPipe = (new List<CipherEnum>()).ToArray();
            encodeType = EncodingType.Base64;
            zType = ZipType.None;
            kHash = KeyHash.Empty;
            CMode2 = CipherMode2.ECB;
        }


        /// <summary>
        /// CipherPipe constructor with an array of <see cref="T:CipherEnum[]"/> as inpipe
        /// </summary>
        /// <param name="cipherEnums">array of <see cref="T:CipherEnum[]"/> as inpipe</param>
        /// <param name="maxpipe">size of max. pipe stages, can't be greater than <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="encType"><see cref="EncodeType"/></param>
        /// <param name="zpType"><see cref="ZipType"/></param>
        /// <param name="kh"><see cref="KeyHash"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        public CipherPipe(CipherEnum[] cipherEnums, uint maxpipe = Constants.PIPE_MAX_LEN,
            EncodingType encType = EncodingType.Base64, ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less

            int isize = Math.Min(((int)cipherEnums.Length), ((int)maxpipe));
            inPipe = new CipherEnum[isize];
            Array.Copy(cipherEnums, inPipe, isize);

            encodeType = encType;
            zType = zpType;
            kHash = kh;
            CMode2 = cmode2;
        }

        /// <summary>
        /// CipherPipe constructor with an array of <see cref="T:string[]"/> cipherAlgos as inpipe
        /// </summary>
        /// <param name="cipherAlgos">array of <see cref="T:string[]"/> as inpipe</param>
        /// <param name="maxpipe">maximum lentgh <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="encType"><see cref="EncodeType"/></param>
        /// <param name="zpType"><see cref="Zip.ZipType"/></param>
        /// <param name="kh"><see cref="KeyHash"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        public CipherPipe(string[] cipherAlgos, uint maxpipe = Constants.PIPE_MAX_LEN, EncodingType encType = EncodingType.Base64,
            ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less

            List<CipherEnum> cipherEnums = new List<CipherEnum>();
            int cnt = 0;
            foreach (string algo in cipherAlgos)
            {
                if (!string.IsNullOrEmpty(algo))
                {
                    CipherEnum cipherAlgo = CipherEnum.Aes;
                    if (!Enum.TryParse<CipherEnum>(algo, out cipherAlgo))
                        cipherAlgo = CipherEnum.Aes;

                    cipherEnums.Add(cipherAlgo);

                    if (++cnt > maxpipe)
                        break;
                }
            }

            inPipe = cipherEnums.ToArray();

            encodeType = encType;
            kHash = kh;
            zType = zpType;
            CMode2 = cmode2;
        }

        /// <summary>
        /// CipherPipe ctor with array of user key bytes
        /// </summary>
        /// <param name="keyBytes">user key bytes</param>
        /// <param name="maxpipe">maximum lentgh <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="encType"><see cref="EncodeType"/></param>
        /// <param name="zpType"><see cref="Zip.ZipType"/></param>
        /// <param name="kh"><see cref="KeyHash"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <param name="streamCiphers"></param>
        /// <exception cref="ArgumentException"></exception>
        public CipherPipe(byte[] keyBytes, uint maxpipe = Constants.PIPE_MAX_LEN,
            EncodingType encType = EncodingType.Base64, ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB, bool streamCiphers = false)
        {
            includeStremCiphers = streamCiphers;
            int moduloMax = (includeStremCiphers) ?
                Constants.PIPE_STREAM_AUTO_MODULO_MAX :
                Constants.PIPE_SYMMCIPHER_AUTO_MODULO_MAX;
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less


            List<CipherEnum> pipeList = new List<CipherEnum>();
            HashSet<byte> hashBytes = new HashSet<byte>();

            for (int i = 0; i < keyBytes.Length && pipeList.Count < maxpipe; i++)
            {
                byte cb = (byte)((int)((int)keyBytes[i] % moduloMax));
                // mit magic add to generate deterministic more on same bytes
                if (hashBytes.Contains(cb) && includeStremCiphers)
                    cb = (byte)((int)(cb + Math.Pow(2, i) + keyBytes.Length) % moduloMax);

                bool addCipherToPUpe = (Constants.PIPE_BUILD_MULTI_SAME_CIPHERS ||
                    (maxpipe < 0x16 && !hashBytes.Contains(cb)));
                if (addCipherToPUpe)
                {
                    if (!hashBytes.Contains(cb)) // TODO: future design
                        hashBytes.Add(cb);

                    CipherEnum cipherEnm = CipherEnumExtensions.ByteCipherDict[cb];
                    pipeList.Add(cipherEnm);

                    Util.Area23Log.LogOriginMsg("SecureCipherPipe",
                        "keybyts[" + i + "]=" + keyBytes[i] + " byte cb = " + (int)cb + " CipherEnum: " + cipherEnm, 2);
                }
            }

            inPipe = pipeList.ToArray();

            zType = zpType;
            encodeType = encType;
            kHash = kh;
            CMode2 = cmode2;

        }

        /// <summary>
        /// Constructs a <see cref="CipherPipe"/> from key and hash
        /// by getting <see cref="T:byte[]">byte[] keybytes</see> with <see cref="CryptHelper.GetUserKeyBytes(string, string, int)"/>
        /// </summary>
        /// <param name="key">secret key to generate pipe</param>
        /// <param name="hash">hash value of secret key</param>
        /// <param name="encType"></param>
        /// <param name="zpType"></param>
        /// <param name="kh"></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <param name="streamCiphers"></param>
        public CipherPipe(string key, string hash, EncodingType encType = EncodingType.Base64,
            ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB, bool streamCiphers = false)
            : this(CryptHelper.GetKeyBytesSimple(key, hash, Constants.PIPE_KEY_HASH_LEN), Constants.PIPE_MAX_LEN, encType, zpType, kh, cmode2, streamCiphers)
        {
            cipherKey = key;
            cipherHash = hash;
        }

        /// <summary>
        /// CipherPipe ctor with only key
        /// </summary>
        /// <param name="key"></param>
        /// <param name="streamCiphers"></param>
        public CipherPipe(string key, bool streamCiphers = false)
            : this(key, EnDeCodeHelper.KeyToHex(key), EncodingType.Base64, ZipType.None, KeyHash.Hex,
                  CipherMode2.ECB, streamCiphers)
        {
            cipherKey = key;
        }

        #endregion ctor CipherPipe


        #region json

        /// <summary>
        /// ToJson 
        /// </summary>
        /// <returns>serialized string</returns>
        public virtual string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

        /// <summary>
        /// FromJson
        /// </summary>
        /// <param name="json">serialized json</param>
        /// <returns><see cref="CipherPipe"/></returns>
        public CipherPipe FromJson(string json)
        {
            CipherPipe pipe = JsonConvert.DeserializeObject<CipherPipe>(json);
            if (pipe == null)
            {
                this.inPipe = pipe.InPipe;
                this.encodeType = pipe.EncodeType;
                this.kHash = pipe.KHash;
                this.zType = pipe.ZType;
                this.cipherKey = pipe.cipherKey;
                this.cipherHash = pipe.cipherHash;
                this.CMode2 = pipe.CMode2;
            }
            return pipe;
        }

        #endregion json

        #region static members EncryptBytesFast DecryptBytesFast

        /// <summary>
        /// Generic encrypt bytes to bytes
        /// </summary>
        /// <param name="inBytes">Array of byte</param>
        /// <param name="cipherAlgo"><see cref="CipherEnum"/> both symmetric and asymetric cipher algorithms</param>
        /// <param name="secretKey">secret key to decrypt</param>
        /// <param name="hash">key's hash</param>
        /// <param name="cmode2"></param>
        /// <returns>encrypted byte Array</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static byte[] EncryptBytesFast(byte[] inBytes, CipherEnum cipherAlgo,
            string secretKey, string hash, KeyHash keyHash, CipherMode2 cmode2 = CipherMode2.ECB)
        {
            if (string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException("seretkey");
            if (string.IsNullOrEmpty(hash))
                // throw new ArgumentNullException("hash");
                hash = "";

            CryptParams cpParams = new CryptParams(cipherAlgo, secretKey, hash, keyHash, cmode2);
            byte[] encryptBytes = inBytes;

            switch (cipherAlgo)
            {
                case CipherEnum.AesNet:
                    Block.AesNet aesNet = new Block.AesNet(cpParams);
                    encryptBytes = aesNet.Encrypt(inBytes);
                    break;
                case CipherEnum.Des3Net:
                    Block.Des3Net des3 = new Block.Des3Net(cpParams);
                    encryptBytes = des3.Encrypt(inBytes);
                    break;
                case CipherEnum.ZenMatrix:
                    encryptBytes = (new Block.ZenMatrix(secretKey, hash, false)).Encrypt(inBytes, true);
                    break;
                case CipherEnum.ZenMatrix2:
                    encryptBytes = (new Block.ZenMatrix2(secretKey, hash, false)).Encrypt(inBytes);
                    break;

                case CipherEnum.AesCcm:
                case CipherEnum.AesGcm:
                case CipherEnum.Ascon:
                case CipherEnum.AsconAead128:
                case CipherEnum.ChachaPoly:
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    encryptBytes = Aead.AeadCipher.Encrypt(cipherAlgo, cpParams.CipherParameters, inBytes);
                    break;

                case CipherEnum.AesWrapPad:
                case CipherEnum.AriaWrapPad:
                case CipherEnum.CamelliaWrap:
                case CipherEnum.Des3Wrap:
                case CipherEnum.DstuWrap:
                case CipherEnum.RC2Wrap:
                case CipherEnum.Rfc3211Wrap:
                case CipherEnum.Rfc3394Wrap:
                case CipherEnum.Rfc5649Wrap:
                case CipherEnum.SeedWrap:
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    encryptBytes = (new Wrap.WrapCipher()).Encrypt(cipherAlgo, cpParams.CipherParameters, inBytes);
                    break;



                case CipherEnum.ChaCha:
                case CipherEnum.ChaCha7539:
                case CipherEnum.Salsa20:
                case CipherEnum.XChaCha20:
                case CipherEnum.XSalsa20:
                case CipherEnum.HC128:
                case CipherEnum.HC256:
                case CipherEnum.Isaac:
                case CipherEnum.RC4:
                case CipherEnum.Vmpc:
                case CipherEnum.VmpcKsa3:
                    cpParams = new CryptParams(cipherAlgo, secretKey, hash);
                    encryptBytes = new Stream.StreamCipherBC(cpParams, true).Encrypt(inBytes);
                    break;

                case CipherEnum.Aes:
                case CipherEnum.AesLight:
                case CipherEnum.Aria:
                case CipherEnum.BlowFish:
                case CipherEnum.Camellia:
                case CipherEnum.Cast5:
                case CipherEnum.Cast6:
                case CipherEnum.Des:
                case CipherEnum.Des3:
                case CipherEnum.Dstu7624:
                case CipherEnum.Fish2:
                case CipherEnum.Fish3:
                case CipherEnum.Gost28147:
                case CipherEnum.Idea:
                case CipherEnum.Noekeon:
                case CipherEnum.RC2:
                case CipherEnum.RC532:
                case CipherEnum.RC564:
                case CipherEnum.RC6:
                case CipherEnum.Rijndael:
                case CipherEnum.Seed:
                case CipherEnum.Serpent:
                case CipherEnum.SM4:
                case CipherEnum.SkipJack:
                case CipherEnum.Tea:
                case CipherEnum.Tnepres:
                case CipherEnum.XTea:
                // case CipherEnum.ZenMatrix:
                // case CipherEnum.ZenMatrix2:
                default:
                    Block.CryptBounceCastle cryptBounceCastle = new Block.CryptBounceCastle(cpParams, true);
                    encryptBytes = cryptBounceCastle.Encrypt(inBytes);
                    break;
            }

            return encryptBytes;
        }

        /// <summary>
        /// Generic decrypt bytes to bytes
        /// </summary>
        /// <param name="cipherBytes">Encrypted array of byte</param>
        /// <param name="cipherAlgo"><see cref="CipherEnum"/>both symmetric and asymetric cipher algorithms</param>
        /// <param name="secretKey">secret key to decrypt</param>
        /// <param name="hash">key's hash</param>
        /// <returns>decrypted byte Array</returns>
        public static byte[] DecryptBytesFast(byte[] cipherBytes, CipherEnum cipherAlgo,
            string secretKey, string hash, KeyHash keyHash,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            if (string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException("seretkey");
            if (string.IsNullOrEmpty(hash))
                hash = "";
            // bool sameKey = true;
            CryptParams cpParams = new CryptParams(cipherAlgo, secretKey, hash, keyHash, cmode2);
            byte[] decryptBytes = cipherBytes;

            switch (cipherAlgo)
            {
                case CipherEnum.AesNet:
                    Block.AesNet aesNet = new Block.AesNet(cpParams);
                    decryptBytes = aesNet.Decrypt(cipherBytes);
                    break;
                case CipherEnum.Des3Net:
                    Block.Des3Net des3 = new Block.Des3Net(cpParams);
                    decryptBytes = des3.Decrypt(cipherBytes);
                    break;
                //case CipherEnum.Rsa:
                //    AsymmetricCipherKeyPair keyPair = Asymmetric.Rsa.RsaGenWithKey(Constants.RSA_PUB, Constants.RSA_PRV);
                //    decryptBytes = Asymmetric.Rsa.DecryptWithPrivate(cipherBytes, keyPair);
                //    break;
                case CipherEnum.ZenMatrix:
                    decryptBytes = (new Block.ZenMatrix(secretKey, hash, false)).Decrypt(cipherBytes);
                    break;
                case CipherEnum.ZenMatrix2:
                    decryptBytes = (new Block.ZenMatrix2(secretKey, hash, false)).Decrypt(cipherBytes);
                    break;

                case CipherEnum.ChaCha:
                case CipherEnum.ChaCha7539:
                case CipherEnum.Salsa20:
                case CipherEnum.XChaCha20:
                case CipherEnum.XSalsa20:
                case CipherEnum.HC128:
                case CipherEnum.HC256:
                case CipherEnum.Isaac:
                case CipherEnum.RC4:
                case CipherEnum.Vmpc:
                case CipherEnum.VmpcKsa3:
                    cpParams = new CryptParams(cipherAlgo, secretKey, hash);
                    decryptBytes = new Stream.StreamCipherBC(cpParams, false).Decrypt(cipherBytes);
                    break;


                case CipherEnum.AesCcm:
                case CipherEnum.AesGcm:
                case CipherEnum.Ascon:
                case CipherEnum.AsconAead128:
                case CipherEnum.ChachaPoly:
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    decryptBytes = Aead.AeadCipher.Decrypt(cipherAlgo, cpParams.CipherParameters, cipherBytes);
                    break;

                case CipherEnum.AesWrapPad:
                case CipherEnum.AriaWrapPad:
                case CipherEnum.CamelliaWrap:
                case CipherEnum.Des3Wrap:
                case CipherEnum.DstuWrap:
                case CipherEnum.RC2Wrap:
                case CipherEnum.Rfc3211Wrap:
                case CipherEnum.Rfc3394Wrap:
                case CipherEnum.Rfc5649Wrap:
                case CipherEnum.SeedWrap:
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    decryptBytes = (new Wrap.WrapCipher()).Decrypt(cipherAlgo, cpParams.CipherParameters, cipherBytes);
                    break;



                case CipherEnum.Aes:
                case CipherEnum.AesLight:
                case CipherEnum.Aria:
                case CipherEnum.BlowFish:
                case CipherEnum.Camellia:
                case CipherEnum.Cast5:
                case CipherEnum.Cast6:
                case CipherEnum.Des:
                case CipherEnum.Des3:
                case CipherEnum.Dstu7624:
                case CipherEnum.Fish2:
                case CipherEnum.Fish3:
                case CipherEnum.Gost28147:
                case CipherEnum.Idea:
                case CipherEnum.Noekeon:
                case CipherEnum.RC2:
                case CipherEnum.RC532:
                case CipherEnum.RC564:
                case CipherEnum.RC6:
                case CipherEnum.Rijndael:
                case CipherEnum.Seed:
                case CipherEnum.Serpent:
                case CipherEnum.SM4:
                case CipherEnum.SkipJack:
                case CipherEnum.Tea:
                case CipherEnum.Tnepres:
                case CipherEnum.XTea:
                // case CipherEnum.ZenMatrix:
                // case CipherEnum.ZenMatrix2:
                default:
                    Block.CryptBounceCastle cryptBounceCastle = new Block.CryptBounceCastle(cpParams, true);
                    decryptBytes = cryptBounceCastle.Decrypt(cipherBytes);
                    break;
            }


            return decryptBytes; // EnDeCodeHelper.GetBytesTrimNulls(decryptBytes);
        }



        /// <summary>
        /// EncrpytT
        /// </summary>
        /// <typeparam name="TRet">
        ///     <see cref="T:string"/>
        ///     <see cref="T:char[]"/>  <see cref="T:IEnumerable{char}"/>
        ///     <see cref="T:bytes[]"/> <see cref="T:IEnumerable{byte}"/>
        /// </typeparam>
        /// <typeparam name="TIn">
        ///     <see cref="T:string"/>
        ///     <see cref="T:char[]"/>  <see cref="T:IEnumerable{char}"/>
        ///     <see cref="T:bytes[]"/> <see cref="T:IEnumerable{byte}"/>
        /// </typeparam>
        /// <param name="tinSource">plain string, char[], byte[], IEnumerable{char}, IEnumerable{bytes}</param>
        /// <param name="cryptKey">Unique deterministic key for either generating the mix of symmetric cipher algorithms in the crypt pipeline 
        /// and unique crypt key for each symmetric cipher algorithm in each stage of the pipe</param>
        /// <param name="hashIv">hashed key Iv</param>
        /// <param name="encoding"><see cref="EncodingType"/> type for encoding encrypted bytes back in plain text></param>
        /// <param name="zipBefore">Zip bytes with <see cref="ZipType"/> before passing them in encrypted stage pipeline. <see cref="ZipTypeExtensions.Zip(ZipType, byte[])"/></param>
        /// <param name="kayHash"><see cref="KeyHash"/> hashing key algorithm</param>
        /// <param name="cmode2"></param>
        /// <returns>encrypted generic type</returns>
        /// <exception cref="CException">is thrown on unknown type</exception>
        public static TRet EncrpytT<TRet, TIn>(TIn tinSource, string cryptKey, string hashIv,
            EncodingType encoding = EncodingType.Base64, ZipType zipBefore = ZipType.None,
            KeyHash kayHash = KeyHash.Hex, CipherMode2 cmode2 = CipherMode2.ECB)
        {
            byte[] stringBytes = new List<byte>().ToArray();
            // construct symmetric cipher pipeline with cryptKey, keyIv, encopding, zipBefore, keyHash and cmode2
            CipherPipe cipherPipe = new CipherPipe(cryptKey, hashIv, encoding, zipBefore, kayHash, cmode2, true);

            if (tinSource is string inString)   // Transform string to bytes
                stringBytes = Encoding.UTF8.GetBytes(inString);
            else if (tinSource is char[] chars)
                stringBytes = Encoding.UTF8.GetBytes(new string(chars));
            else if (tinSource is IEnumerable<char> charsIEnumerable)
                stringBytes = Encoding.UTF8.GetBytes(new string(charsIEnumerable.ToArray()));
            else if (tinSource is byte[] inBytes)
                stringBytes = inBytes;
            else if (tinSource is IEnumerable<byte> bytesEnumerable)
                stringBytes = bytesEnumerable.ToArray();
            else throw new CException($"Unknown type Exception, type {typeof(TIn)} is not supported.");

            // zip if requested
            byte[] zippedBytes = (zipBefore != ZipType.None) ? zipBefore.Zip(stringBytes) : stringBytes;
            // encrypt in a marry go round way
            byte[] encryptedBytes = cipherPipe.MerryGoRoundEncrpyt(zippedBytes, cryptKey, hashIv, cmode2);
            // encode after encryption pipe
            String encryptedString = encoding.GetEnCoder().Encode(encryptedBytes);

            TRet result = default(TRet);
            if (typeof(TRet) == typeof(string))
                result = (TRet)(object)encryptedString;
            else if (typeof(TRet) == typeof(char[]))
                result = (TRet)(object)encryptedString.ToCharArray();
            else if (typeof(TRet) == typeof(IEnumerable<char>))
                result = (TRet)(object)encryptedString.ToCharArray();
            else if (typeof(TRet) == typeof(byte[]))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetBytes(encryptedString);
            else if (typeof(TRet) == typeof(IEnumerable<byte>))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetBytes(encryptedString);
            else throw new CException($"Unknown type Exception, type {typeof(TRet)} is not supported.");

            return result;
        }

        /// <summary>
        ///  DecrpytT generic decryption method
        /// </summary>
        /// <typeparam name="TRet">return type 
        ///     <see cref="T:string"/>
        ///     <see cref="T:char[]"/>  <see cref="T:IEnumerable{char}"/>
        ///     <see cref="T:bytes[]"/> <see cref="T:IEnumerable{byte}"/>
        /// </typeparam>
        /// <typeparam name="TIn"></typeparam>
        /// <param name="tinSource">encrypted message</param>
        /// <param name="cryptKey">Unique deterministic key for either generating the mix of symmetric cipher algorithms in the crypt pipeline 
        /// and unique crypt key for each symmetric cipher algorithm in each stage of the pipe</param>
        /// <param name="decoding"><see cref="EncodingType"/> type for encoding encrypted bytes back in plain text></param>
        /// <param name="unzipAfter"><see cref="ZipType"/> and <see cref="ZipTypeExtensions.Unzip(ZipType, byte[])"/></param>
        /// <param name="keyHash"><see cref="KeyHash"/> hashing key algorithm</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns>Decrypted generic TRet</returns>
        /// <exception cref="CException">is thrown on unknown type</exception>
        public static TRet DecrpytT<TRet, TIn>(TIn tinSource, string cryptKey, string hashIv,
                EncodingType decoding = EncodingType.Base64, ZipType unzipAfter = ZipType.None,
                KeyHash keyHash = KeyHash.Hex, CipherMode2 cmode2 = CipherMode2.ECB)
        {

            hashIv = hashIv ?? keyHash.Hash(cryptKey);
            byte[] stringBytes = new List<byte>().ToArray();
            // create symmetric cipher pipe for decryption with crypt key and pass pipeString as out param
            CipherPipe cPipe = new CipherPipe(cryptKey, hashIv, decoding, unzipAfter, keyHash, cmode2, true);
            string pipeString = cPipe.PipeString;
            string incomingEncoded = string.Empty;

            if (tinSource is string inString)
                incomingEncoded = inString;
            else if (tinSource is char[] chars)
                incomingEncoded = chars.ToString();
            else if (tinSource is IEnumerable<char> charsIEnumerable)
                incomingEncoded = new string(charsIEnumerable.ToArray());
            else if (tinSource is byte[] inBytes)
                incomingEncoded = System.Text.Encoding.UTF8.GetString(inBytes);
            else if (tinSource is IEnumerable<byte> bytesEnumerable)
                incomingEncoded = System.Text.Encoding.UTF8.GetString(bytesEnumerable.ToArray());
            else throw new CException($"Unknown type Exception, type {typeof(TIn)} is not supported.");

            // get bytes from encrypted encoded string dependent on the encoding type (uu, base64, base32,..)
            byte[] cipherBytes = decoding.GetEnCoder().Decode(incomingEncoded);
            // staged decryption of bytes
            byte[] intermediatBytes = cPipe.DecrpytRoundGoMerry(cipherBytes, cryptKey, keyHash.Hash(cryptKey), cmode2);
            // Unzip after if necessary
            byte[] decryptedBytes = (unzipAfter != ZipType.None) ? unzipAfter.Unzip(intermediatBytes) : intermediatBytes;

            TRet result = default(TRet);
            if (typeof(TRet) == typeof(string))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetString(decryptedBytes);
            else if (typeof(TRet) == typeof(char[]))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetString(decryptedBytes).ToCharArray();
            else if (result is IEnumerable<char> charsEnumerable)
                result = (TRet)(object)System.Text.Encoding.UTF8.GetString(decryptedBytes).ToCharArray();
            else if (typeof(TRet) == typeof(byte[]))
                result = (TRet)(object)decryptedBytes;
            else if (result is IEnumerable<byte> bytesIEnumerable)
                result = (TRet)(object)decryptedBytes;
            else throw new CException($"Unknown type Exception, type {typeof(TRet)} is not supported.");

            return result;
        }


        #endregion static members EncryptBytesFast DecryptBytesFast

        #region multiple rounds en-de-cryption

        /// <summary>
        /// MerryGoRoundEncrpyt starts merry to go arround from left to right in clock hour cycle
        /// </summary>
        /// <param name="inBytes">plain <see cref="T:byte[]"/> to encrypt</param>
        /// <param name="secretKey">user secret key to use for all symmetric cipher algorithms in the pipe</param>
        /// <param name="hashIv">hash key iv relational to secret key</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns>encrypted byte[]</returns>
        public virtual byte[] MerryGoRoundEncrpyt(byte[] inBytes, string secretKey, string hashIv, CipherMode2 cmode2)
        {
            if (InPipe == null || inPipe.Length == 0)   // return immideate, when zero round cipher merry go round
                return inBytes;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                secretKey = "";
            string hash = hashIv ?? "";
            if (string.IsNullOrEmpty(hash) && !string.IsNullOrEmpty(secretKey))
                hash = (KHash != null) ? KHash.Hash(secretKey) : EnDeCodeHelper.KeyToHex(secretKey);
            cipherKey = string.IsNullOrEmpty(secretKey) ? cipherKey : secretKey;
            cipherHash = hash;
            CMode2 = cmode2;

#if STAGE_DICT_PIPE_DBG
                stageDictionary = new Dictionary<CipherEnum, byte[]>();
#endif
            byte[] encryptedBytes = new byte[inBytes.Length];
            foreach (CipherEnum cipher in InPipe)
            {
                encryptedBytes = EncryptBytesFast(inBytes, cipher, cipherKey, cipherHash, KHash, CMode2);
                inBytes = encryptedBytes;
#if STAGE_DICT_PIPE_DBG
                    stageDictionary.Add(cipher, encryptedBytes);
#endif
            }

            return encryptedBytes;
        }

        /// <summary>
        /// DecrpytRoundGoMerry against clock turn -
        /// starts merry to turn arround from right to left against clock hour cycle 
        /// </summary>
        /// <param name="cipherBytes">encrypted byte array</param>
        /// <param name="secretKey">user secret key, normally email address</param>
        /// <param name="hashIv">hash relational to secret kay</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns><see cref="T:byte[]"/> plain bytes</returns>
        public virtual byte[] DecrpytRoundGoMerry(byte[] cipherBytes, string secretKey, string hashIv, CipherMode2 cmode2)
        {
            if (OutPipe == null || OutPipe.Length == 0) // when 0 rounds carusell, return immideate inBytes
                return cipherBytes;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                secretKey = "";
            string hash = hashIv ?? "";
            if (string.IsNullOrEmpty(hash) && !string.IsNullOrEmpty(secretKey))
                hash = (KHash != null) ? KHash.Hash(secretKey) : EnDeCodeHelper.KeyToHex(secretKey);
            cipherKey = string.IsNullOrEmpty(secretKey) ? cipherKey : secretKey;
            cipherHash = hash;
            CMode2 = cmode2;

#if STAGE_DICT_PIPE_DBG
                 stageDictionary = new Dictionary<CipherEnum, byte[]>();
#endif
            byte[] decryptedBytes = new byte[cipherBytes.Length];
            foreach (CipherEnum cipher in OutPipe)
            {
                decryptedBytes = DecryptBytesFast(cipherBytes, cipher, cipherKey, cipherHash, KHash, cmode2);
                cipherBytes = decryptedBytes;
#if STAGE_DICT_PIPE_DBG
                    stageDictionary.Add(cipher, cipherBytes);
#endif
            }

            return decryptedBytes;
        }


        /// <summary>
        /// EncrpytTextGoRounds encrypts text with cipher pipe pipeline
        /// </summary>
        /// <param name="inString">plain text to encrypt</param>
        /// <param name="cryptKey">prviate key for encryption</param>
        /// <param name="hashIv">private hash for encryption</param>
        /// <param name="encoding"><see cref="EncodingType"/></param>
        /// <param name="zipBefore"><see cref="ZipType"/></param>
        /// <param name="keyHash"><see cref="KeyHash"/></param>
        /// <param name="cmode2"></param>
        /// <returns>UTF9 emcoded encrypted string without binary data</returns>
        public virtual string EncrpytTextGoRounds(
            string inString,
            string cryptKey,
            string hashIv,
            EncodingType encoding = EncodingType.Base64,
            ZipType zipBefore = ZipType.None,
            KeyHash keyHash = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            if (string.IsNullOrEmpty(hashIv))
                cipherHash = (!string.IsNullOrEmpty(cryptKey)) ? keyHash.Hash(cryptKey) : "";
            else
                cipherHash = hashIv;

            // Transform string to bytes
            // byte[] inBytes = EnDeCodeHelper.GetBytesFromString(inString);
            byte[] inBytes = System.Text.Encoding.UTF8.GetBytes(inString);
            // zip if requested
            byte[] zippedBytes = (zipBefore != ZipType.None) ? zipBefore.Zip(inBytes) : inBytes;

            // now encrypt with pipe
            byte[] encryptedBytes = MerryGoRoundEncrpyt(zippedBytes, cryptKey, cipherHash, CMode2);

            // Encode pipes by encodingType, e.g. base64, uu, hex16, ...
            string encrypted = encoding.GetEnCoder().Encode(encryptedBytes);

            return encrypted;
        }


        /// <summary>
        /// decrypt encoded encrypted text
        /// </summary>
        /// <param name="cryptedEncodedMsg">encoded encrypted ASCII string</param>
        /// <param name="cryptKey">prviate key for encryption</param>
        /// <param name="hashIv">private hash for encryption</param>
        /// <param name="decoding"><see cref="EncodingType"/></param>
        /// <param name="unzipAfter"><see cref="ZipType"/></param>
        /// <param name="keyHash"><see cref="KeyHash"/></param>
        /// <param name="cmode2"></param>
        /// <returns>decrypted UTF8 string, containing no binary data</returns>
        public virtual string DecryptTextRoundsGo(
            string cryptedEncodedMsg,
            string cryptKey,
            string hashIv,
            EncodingType decoding = EncodingType.Base64,
            ZipType unzipAfter = ZipType.None,
            KeyHash keyHash = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            int idx = -1;
            cipherKey = cryptKey;
            cipherHash = (string.IsNullOrEmpty(hashIv)) ?
                ((!string.IsNullOrEmpty(cryptKey)) ? keyHash.Hash(cryptKey) : "") : hashIv;

            // Decoded encoded bytes first, if necessary
            byte[] cipherBytes = (decoding != EncodingType.None) ?
                decoding.GetEnCoder().Decode(cryptedEncodedMsg) :
                System.Text.Encoding.UTF8.GetBytes(cryptedEncodedMsg);


            // perform multi crypt pipe stages
            byte[] intermediatBytes = DecrpytRoundGoMerry(cipherBytes, cipherKey, cipherHash, CMode2);
            // Unzip after all, if it's necessary
            byte[] decryptedBytes = (unzipAfter != ZipType.None) ? unzipAfter.Unzip(intermediatBytes) : intermediatBytes;

            string decrypted = System.Text.Encoding.UTF8.GetString(decryptedBytes);

            if ((idx = decrypted.IndexOf('\0')) > -1)
            {
                int lastIdx = decrypted.LastIndexOf('\0');
                decrypted = decrypted.Substring(0, lastIdx - 1);
                if (((idx = decrypted.IndexOf('\0')) > -1) && lastIdx > idx)
                    decrypted = decrypted.Substring(0, idx);
            }

            return decrypted;
        }


        public virtual byte[] EncrpytGoRounds(byte[] inBytes, string secretKey,
            ZipType zipBefore = ZipType.None, KeyHash keyHash = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            ZType = zipBefore;
            KHash = keyHash;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                throw new ArgumentNullException("seretkey");

            cipherKey = (!string.IsNullOrEmpty(secretKey)) ? secretKey : cipherKey;
            cipherHash = keyHash.Hash(secretKey);
            CMode2 = cmode2;
            // zip if requested
            byte[] zippedBytes = (zipBefore != ZipType.None) ? zipBefore.Zip(inBytes) : inBytes;
            // encrypt in a marry go round way
            return MerryGoRoundEncrpyt(zippedBytes, secretKey, cipherHash, cmode2);
        }


        public virtual byte[] DecrpytRoundsGo(byte[] cipherBytes, string secretKey,
            ZipType unzipAfter = ZipType.None, KeyHash keyHash = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                throw new ArgumentNullException("seretkey");

            cipherKey = (!string.IsNullOrEmpty(secretKey)) ? secretKey : cipherKey;
            cipherHash = keyHash.Hash(secretKey);
            ZType = unzipAfter;
            KHash = keyHash;
            CMode2 = cmode2;

            // perform multi crypt pipe stages
            byte[] intermediatBytes = DecrpytRoundGoMerry(cipherBytes, secretKey, keyHash.Hash(secretKey), cmode2);
            // Unzip after if necessary
            byte[] decryptedBytes = (unzipAfter != ZipType.None) ? unzipAfter.Unzip(intermediatBytes) : intermediatBytes;

            return decryptedBytes;
        }



        /// <summary>
        /// EncryptEncodeBytes
        /// </summary>
        /// <param name="inBytes">incoming bytes</param>
        /// <param name="secretKey">user private key</param>
        /// <param name="hashIV">hashed secret key</param>
        /// <param name="encType">encoding ascii type, e.g. base64, uu, xx</param>
        /// <param name="zipBefore">compression method to zip plain file before encrypting and encoding pipe processed</param>
        /// <param name="keyHash">hashing type of hashing method to hash key</param>
        /// <param name="cmode2"><see cref="CipherMode2" /></param>
        /// <returns>encrypted and encoded byte[] array</returns>
        public virtual byte[] EncryptEncodeBytes(byte[] inBytes, string secretKey, string hashIV,
                EncodingType encType = EncodingType.Base64,
                ZipType zipBefore = ZipType.None, KeyHash keyHash = KeyHash.Hex,
                CipherMode2 cmode2 = CipherMode2.ECB)
        {
            encodeType = encType;
            ZType = zipBefore;
            KHash = keyHash;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                secretKey = "";

            cipherKey = (!string.IsNullOrEmpty(secretKey)) ? secretKey : cipherKey;
            if (string.IsNullOrEmpty(hashIV))
                cipherHash = (!string.IsNullOrEmpty(secretKey)) ? keyHash.Hash(secretKey) : "";
            else
                cipherHash = hashIV;
            CMode2 = cmode2;

            // zip if requested
            byte[] zippedBytes = (zipBefore != ZipType.None) ? zipBefore.Zip(inBytes) : inBytes;
            // now encrypt with pipe
            byte[] outBytes = MerryGoRoundEncrpyt(zippedBytes, secretKey, cipherHash, CMode2);
            // encode after encryption pipe
            if (encType == EncodingType.None)
                return outBytes;

            return System.Text.Encoding.UTF8.GetBytes(encType.GetEnCoder().Encode(outBytes));
        }


        /// <summary>
        /// DecodeDecrpytBytes, decodes and decryptes a byte[] array
        /// </summary>
        /// <param name="encodedBytes">encoded encrypted bytes</param>
        /// <param name="secretKey">user private key</param>
        /// <param name="hashIV">hashed secret key</param>
        /// <param name="encType">encoding ascii type, e.g. base64, uu, xx</param>
        /// <param name="unzipAfter">compression method to unzip after pipe processed</param>
        /// <param name="keyHash">hashing type of hashing method to hash key</param>
        /// <param name="cmode2"></param>
        /// <returns>decrypted and decoded byte[] array</returns>
        public virtual byte[] DecodeDecrpytBytes(byte[] encodedBytes, string secretKey, string hashIV,
                                                EncodingType encType = EncodingType.Base64,
                                                ZipType unzipAfter = ZipType.None, KeyHash keyHash = KeyHash.Hex,
                                                CipherMode2 cmode2 = CipherMode2.ECB)
        {
            encodeType = encType;
            ZType = unzipAfter;
            KHash = keyHash;
            CMode2 = cmode2;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                secretKey = "";

            cipherKey = (!string.IsNullOrEmpty(secretKey)) ? secretKey : cipherKey;
            if (string.IsNullOrEmpty(hashIV))
                cipherHash = (!string.IsNullOrEmpty(secretKey)) ? keyHash.Hash(secretKey) : "";
            else
                cipherHash = hashIV;
            cipherHash = hashIV;

            // Decoded encoded bytes first, if necessary
            byte[] cipherBytes = (encType != EncodingType.None) ?
                encodeType.GetEnCoder().Decode(System.Text.Encoding.UTF8.GetString(encodedBytes)) :
                encodedBytes;
            // perform multi crypt pipe stages
            byte[] intermediatBytes = DecrpytRoundGoMerry(cipherBytes, secretKey, cipherHash, CMode2);
            // Unzip after all, if it's necessary
            byte[] decryptedBytes = (unzipAfter != ZipType.None) ? unzipAfter.Unzip(intermediatBytes) : intermediatBytes;

            return decryptedBytes;
        }


        /// <summary>
        /// Multi functional 
        /// <see cref="EncryptEncodeBytes(byte[], string, string, EncodingType, ZipType, KeyHash, CipherMode2)"/>
        /// <see cref="DecodeDecrpytBytes(byte[], string, string, EncodingType, ZipType, KeyHash, CipherMode2)"/>
        /// </summary>
        /// <param name="inBytes">incoming bytes</param>
        /// <param name="secretKey">user private key</param>
        /// <param name="hashIV">hashed secret key</param>
        /// <param name="directionDecrypt">true for decryption, false for encryption</param>
        /// <param name="encType">encoding ascii type, e.g. base64, uu, xx</param>
        /// <param name="zip">compression method to zip before or unzip after pipe processed</param>
        /// <param name="keyHash">hashing type of hashing method to hash key</param>
        /// <param name="cmode2"></param>
        /// <returns>transformed byte array</returns>
        public virtual byte[] CryptCodeBytes(byte[] inBytes,
                                                string secretKey,
                                                string hashIV,
                                                bool directionDecrypt = false,
                                                EncodingType encType = EncodingType.Base64,
                                                ZipType zip = ZipType.None,
                                                KeyHash keyHash = KeyHash.Hex,
                                                CipherMode2 cmode2 = CipherMode2.ECB)
        {
            return (!directionDecrypt) ?
                EncryptEncodeBytes(inBytes, secretKey, hashIV, encType, zip, keyHash, cmode2) :
                DecodeDecrpytBytes(inBytes, secretKey, hashIV, encType, zip, keyHash, cmode2);
        }


        #endregion multiple rounds en-de-cryption

        #region graphics bmp creation
#pragma warning disable CA1416 // Validate platform compatibility

        /// <summary>
        /// GenerateEncryptPipeImage - generates image for symmetric cipher encryption pipeline
        /// </summary>
        /// <returns><see cref="Image">the image</see></returns>
        public virtual Image GenerateEncryptPipeImage()
        {
            System.Drawing.Bitmap mergeimg = new Bitmap(Properties.Resource.BlankEncrypt_640x108, new Size(Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT)), ximage;
            System.Drawing.Bitmap gifStartImage = new Bitmap(Properties.Resource.BlankEncrypt_640x108, new Size(Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));
            List<Bitmap> bitmaps = new List<Bitmap>();

            string bmpName = "";
            int w = Constants.PIPE_IMG_WIDTH_OFFSET, offset = 0, startset = 0;
            if (this.ZType != Area23.At.Framework.Library.Zfx.ZipType.None)
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.block_arrow_right_zip, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(0, 20, w, 64));
                    string drawString = this.ZType.ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Bold);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#df0fef"));
                    float x = offset + 1.0F;
                    float y = 82.5F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                    startset += w;
                }
                gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);
                bitmaps.Add(gifStartImage);
            }

            startset = offset;

            for (int i = 0; (i < this.InPipe.Length); i++)
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    CipherEnum cipher = this.InPipe[i];
                    char ch = cipher.GetCipherChar();
                    bmpName = $"arrow_right-{i:x1}";
                    if (cipher.IsStreamCipher())
                        bmpName = $"Arrow_Sharp_Right_{i:x1}";
                    if (cipher.IsAeadCipher())
                        bmpName = $"AeadArrow{i:x1}";
                    if (cipher.IsWrapCipher())
                        bmpName = $"WrapArrow{i:x1}";

                    object obj = Properties.Resource.ResourceManager.GetObject(bmpName, CultureInfo.CurrentCulture);
                    ximage = new Bitmap(((System.Drawing.Bitmap)(obj)));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    offset += w;
                }
                if (gifStartImage == null)
                    gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);
                bitmaps.Add(new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));
            }

            offset = startset;

            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
            {
                for (int i = 0; (i < this.InPipe.Length); i++)
                {
                    Color color = (i < 5) ? ColorTranslator.FromHtml("#0000ee") : ColorTranslator.FromHtml("#0000dd");
                    string drawString = this.InPipe[i].ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(color);
                    float x = offset;
                    float y = 2F + ((i % 4) * 23.0F);
                    switch (i)
                    {
                        case 0: y = 1F; break;
                        case 1: x = offset - 1.0F; y = 84F; break;
                        case 2: x = offset - 1.5F; y = 1F; break;
                        case 3: x = offset - 2.0F; y = 86F; break;
                        case 4: x = offset - 2.5F; y = 2F; break;
                        case 5: x = offset - 3.0F; y = 84F; break;
                        case 6: x = offset - 3.5F; y = 2F; break;
                        case 7:
                            x = offset - 4.0F; y = 76F;
                            drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Bold); break;
                        default: y = 1F + ((i % 4) * 23.0F); break;
                    }
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                }
            }
            bitmaps.Add(new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));

            gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);

            if (this.EncodeType != Area23.At.Framework.Library.Crypt.EnDeCoding.EncodingType.None)
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.encoding_right_end_0, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    string drawString = this.EncodeType.ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Bold);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#bf0fef"));
                    float x = offset + 1.0F;
                    float y = 4.0F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                }
                bitmaps.Add(new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));
                gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);
            }


            using (System.Drawing.Graphics gs = System.Drawing.Graphics.FromImage(mergeimg))
            {

                Color gcol = ColorTranslator.FromHtml("#a0b0a0");
                string gString = this.CipherBytesString;
                Font gFont = new Font("Microsoft Sans Serif", 10, FontStyle.Regular);
                SolidBrush gBrush = new SolidBrush(gcol);
                float gx = 10;
                float gy = 78F;
                StringFormat gFormat = new StringFormat();
                gFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                gs.DrawString(gString, gFont, gBrush, gx, gy, gFormat);


                Color scol = ColorTranslator.FromHtml("#80a090");
                string sString = this.PipeString;
                Font sFont = new Font("Microsoft Sans Serif", 10, FontStyle.Regular);
                SolidBrush sBrush = new SolidBrush(scol);
                float sx = 469;
                float sy = 2F;
                StringFormat sFormat = new StringFormat();
                sFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                gs.DrawString(sString, sFont, sBrush, sx, sy, sFormat);

            }

            #region commented out animated gif encoder
            //TimeSpan ts = new TimeSpan(0, 0, 0, 0, 125);
            //GifEncoder gifAnimEncoder = new GifEncoder(bitmaps.ToArray(), 1, ts);
            //Bitmap animGif = new Bitmap(gifAnimEncoder._memoryStream, false);
            //return animGif;
            // animGif.Save("H:\\tmp\\" + DateTime.Now.ToString("yyyy-MM-DD_hhmmss") + ".gif");
            // gifAnimEncoder.Dispose();
            #endregion commented out animated gif encoder

            return gifStartImage;
        }

        /// <summary>
        /// GenerateDecryptPipeImage generates an image for decrypt symmetric cipher pipeline 
        /// </summary>
        /// <returns><see cref="Image">the image</see></returns>
        public virtual Image GenerateDecryptPipeImage()
        {
            System.Drawing.Bitmap mergeimg = new Bitmap(Properties.Resource.BlankDecrypt_640x108, new Size(Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT)), ximage;
            // mergeimg = new Bitmap(Constants.PIPE_IMG_WIDTH,  Constants.PIPE_IMG_HEIGHT);
            string bmpName = "";
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
            {
                int w = Constants.PIPE_IMG_WIDTH_OFFSET, offset = 0, startset = 0;
                if (this.EncodeType != Area23.At.Framework.Library.Crypt.EnDeCoding.EncodingType.None)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.encoding_right_0, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    string drawString = this.EncodeType.ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#fa0ade"));
                    float x = offset + 1F;
                    float y = 86F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                    startset += w;
                }

                for (int i = 0; (i < this.OutPipe.Length); i++)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    int r = Constants.PIPE_REVERSE_FROM - i;

                    CipherEnum cipher = this.OutPipe[i];
                    char ch = cipher.GetCipherChar();
                    bmpName = $"arrow_right-{r:x1}";
                    if (cipher.IsStreamCipher())
                        bmpName = $"Arrow_Sharp_Right_{i:x1}";
                    if (cipher.IsAeadCipher())
                        bmpName = $"AeadArrow{i:x1}";
                    if (cipher.IsWrapCipher())
                        bmpName = $"WrapArrow{i:x1}";

                    object obj = Properties.Resource.ResourceManager.GetObject(bmpName, CultureInfo.CurrentCulture);
                    ximage = new Bitmap(((System.Drawing.Bitmap)(obj)), new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    offset += w;
                }

                offset = startset;
                for (int i = 0; (i < this.OutPipe.Length); i++)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    int r = Constants.PIPE_REVERSE_FROM - i;
                    Color color = (i < 4) ? ColorTranslator.FromHtml("#2200aa") : ColorTranslator.FromHtml("#0000dd");
                    string drawString = this.OutPipe[i].ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(color);
                    float x = offset + 2.0F;
                    float y = 1.5F + ((i % 4) * 23.0F);
                    switch (i)
                    {
                        case 0: y = 1F; break;
                        case 1: x = offset - 1.0F; y = 84F; break;
                        case 2: x = offset - 1.5F; y = 1F; break;
                        case 3: x = offset - 2.0F; y = 86F; break;
                        case 4: x = offset - 2.5F; y = 2F; break;
                        case 5: x = offset - 3.0F; y = 84F; break;
                        case 6: x = offset - 3.5F; y = 2F; break;
                        case 7:
                            x = offset - 4.0F; y = 76F;
                            drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Bold); break;
                        default: y = 1F + ((i % 4) * 23.0F); break;
                    }
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                }

                if (this.ZType != Area23.At.Framework.Library.Zfx.ZipType.None)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.compress_right_end_0, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    string drawString = this.ZType.GetUnzipString();
                    Font drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#fa0ade"));
                    float x = offset + 2.4F;
                    float y = 3.8F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                }
            }


            using (System.Drawing.Graphics gs = System.Drawing.Graphics.FromImage(mergeimg))
            {

                Color gcol = ColorTranslator.FromHtml("#a0b0a0");
                string gString = this.CipherBytesString;
                Font gFont = new Font("Microsoft Sans Serif", 10, FontStyle.Regular);
                SolidBrush gBrush = new SolidBrush(gcol);
                float gx = 10;
                float gy = 78F;
                StringFormat gFormat = new StringFormat();
                gFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                gs.DrawString(gString, gFont, gBrush, gx, gy, gFormat);


                Color scol = ColorTranslator.FromHtml("#80a090");
                string sString = this.PipeString;
                Font sFont = new Font("Microsoft Sans Serif", 10, FontStyle.Regular);
                SolidBrush sBrush = new SolidBrush(scol);
                float sx = 469;
                float sy = 2F;
                StringFormat sFormat = new StringFormat();
                sFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                gs.DrawString(sString, sFont, sBrush, sx, sy, sFormat);

            }


            return mergeimg;
        }

#pragma warning restore CA1416 // Validate platform compatibility
        #endregion graphics bmp creation

        #region old code out commented
        //public static CipherEnum SymmCipherToCipher(SymmCipherEnum sCipher)
        //{
        //    return sCipher.ToCipherEnum();
        //}
        #endregion old code out commented

    }

}
