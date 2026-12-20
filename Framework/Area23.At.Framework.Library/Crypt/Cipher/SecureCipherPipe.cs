using Area23.At.Framework.Library.Cqr;
using Area23.At.Framework.Library.Crypt.Cipher.Aead;
using Area23.At.Framework.Library.Crypt.Cipher.Block;
using Area23.At.Framework.Library.Crypt.Cipher.Stream;
using Area23.At.Framework.Library.Crypt.Cipher.Wrap;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Static;
using Area23.At.Framework.Library.Zfx;
using Newtonsoft.Json;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Modes;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Text;

namespace Area23.At.Framework.Library.Crypt.Cipher.Symmetric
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
    /// 2026-03-02 alert changed mode back from  "CFB" to "ECB"
    /// Reason: Ugly bug in following pipeline SM4 => SkipJack => Serpent => Seed => Fish3 => Des3 in CFB mode
    /// consequences:  more fully deterministic math bijective again proper symmertric cipher en-/decryption in pipe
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
    public class SecureCipherPipe : CipherPipe
    {

        #region fields and properties

        /// <summary>
        /// <see cref="T:KeyHash[]"/> array of 8 keyhashes (not KeyHash.Empty, KeyHash.Oct)
        /// </summary>
        private static readonly KeyHash[] secureHashes = {
            KeyHash.BCrypt,     // KeyHash.CShake, KeyHash.Dstu7564,
            KeyHash.MD5,
            KeyHash.Hex,        // KeyHash.Oct, 
            KeyHash.OpenBSDCrypt,
            KeyHash.SCrypt,     // KeyHash.Sha1,
            KeyHash.Sha256,     // KeyHash.Sha384, KeyHash.Sha512,
            KeyHash.RipeMD256,  // KeyHash.TupleHash,
            KeyHash.Whirlpool
        };

        protected string cipherKeyHash; // this is the hash of the user key, e.g. email address, which is used to generate the pipe and the keys for each stage in pipe

        public new string PipeFullExtension
        {
            get
            {
                string miniPipe = (InPipe == null || InPipe.Length == 0) ? "" : "." + CMode2.ToString() + "." + PipeString;
                // (InPipe == null || InPipe.Length == 0) ? "" : "." + PipeString;
                string miniPipeExt = zType.GetZipTypeExtension() + miniPipe + encodeType.GetEnCodingExtension();
                return miniPipeExt;
            }
        }


        #endregion fields and properties

        #region ctor SecureCipherPipe

        /// <summary>
        /// parameterless default constructor for <see cref="SecureCipherPipe"/>
        /// </summary>
        public SecureCipherPipe()
        {
            cipherKeyHash = ""; //
            cipherHash = "";
            cipherKey = "";
            inPipe = (new List<CipherEnum>()).ToArray();
            encodeType = EncodingType.Base64;
            zType = ZipType.GZip;
            CMode2 = CiffreMode.defaultCipherMode2;
        }


        /// <summary>
        /// SecureCipherPipe constructor with an array of <see cref="T:CipherEnum[]"/> as inpipe
        /// </summary>
        /// <param name="cipherEnums">array of <see cref="T:CipherEnum[]"/> as inpipe</param>
        /// <param name="maxpipe">size of max. pipe stages, can't be greater than <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        public SecureCipherPipe(CipherEnum[] cipherEnums, uint maxpipe, CipherMode2 cmode2)
        {
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less

            int isize = Math.Min(((int)cipherEnums.Length), ((int)maxpipe));
            inPipe = new CipherEnum[isize];
            Array.Copy(cipherEnums, inPipe, isize);

            encodeType = EncodingType.Base64;
            zType = ZipType.GZip;
            CMode2 = cmode2;
        }

        /// <summary>
        /// SecureCipherPipe constructor with an array of <see cref="T:string[]"/> cipherAlgos as inpipe
        /// </summary>
        /// <param name="cipherAlgos">array of <see cref="T:string[]"/> as inpipe</param>
        /// <param name="maxpipe">maximum lentgh <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        public SecureCipherPipe(string[] cipherAlgos, uint maxpipe, CipherMode2 cmode2)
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

                    if ((cipherEnums.Count > (maxpipe - 1)) || ++cnt > maxpipe)
                        break;
                }
            }

            int pipeSize = Math.Min(cipherEnums.Count, Constants.PIPE_MAX_LEN);
            inPipe = new CipherEnum[pipeSize];
            Array.Copy(cipherEnums.ToArray(), inPipe, pipeSize);

            zType = ZipType.GZip;
            encodeType = EncodingType.Base64;
            CMode2 = cmode2;
        }

        /// <summary>
        /// SecureCipherPipe ctor with array of user key bytes
        /// </summary>
        /// <param name="keyBytes">user key bytes</param>
        /// <param name="maxpipe">maximum lentgh <see cref="Constants.PIPE_MAX_LEN"/></param>        
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <param name="otherCiphers"></param>
        /// <exception cref="ArgumentException"></exception>
        public SecureCipherPipe(byte[] keyBytes, uint maxpipe, CipherMode2 cmode2, bool otherCiphers = false)
        {
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less

            includeStremCiphers = otherCiphers;
            int modulo = (otherCiphers) ?
                Constants.PIPE_STREAM_AUTO_MODULO_MAX :
                Constants.PIPE_SYMMCIPHER_AUTO_MODULO_MAX;

            List<CipherEnum> pipeList = new List<CipherEnum>();
            HashSet<byte> hashBytes = new HashSet<byte>();

            for (int i = 0, j = 0; i < keyBytes.Length && j < maxpipe && pipeList.Count < maxpipe; i++)
            {
                byte cb = (byte)((int)((int)keyBytes[i] % modulo));
                // mit magic add to generate deterministic more on same bytes
                if (hashBytes.Contains(cb) && otherCiphers)
                    cb = (byte)((int)(cb + Math.Pow(2, i) + keyBytes.Length) % modulo);

                bool addCipherToPUpe = (Constants.PIPE_BUILD_MULTI_SAME_CIPHERS ||
                    (maxpipe < 0x16 && !hashBytes.Contains(cb)));
                if (addCipherToPUpe && pipeList.Count < maxpipe + 1)
                {
                    if (!hashBytes.Contains(cb))
                        hashBytes.Add(cb);

                    CipherEnum cipherEnm = CipherEnumExtensions.ByteCipherDict[cb];
                    pipeList.Add(cipherEnm);

                    Util.Area23Log.LogOriginMsg("SecureCipherPipe",
                        "keybyts[" + i + "]=" + keyBytes[i] + " byte cb = " + (int)cb + " CipherEnum: " + cipherEnm, 2);
                    j++;
                }
            }

            int pipeSize = Math.Min(pipeList.Count, Constants.PIPE_MAX_LEN);
            inPipe = new CipherEnum[pipeSize];
            Array.Copy(pipeList.ToArray(), inPipe, pipeSize);

            zType = ZipType.GZip;
            encodeType = EncodingType.Base64;
            CMode2 = cmode2;

        }

        /// <summary>
        /// Constructs a <see cref="SecureCipherPipe"/> from key and hash
        /// by getting <see cref="T:byte[]">byte[] keybytes</see> with <see cref="CryptHelper.GetUserKeyBytes(string, string, int)"/>
        /// </summary>
        /// <param name="keyHash">secret key to generate pipe</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <param name="streamCiopher"></param>
        public SecureCipherPipe(string keyHash, CipherMode2 cmode2, bool streamCiopher = false)
            : this(CryptHelper.GetKeyBytesSingle(keyHash, 16), Constants.PIPE_MAX_LEN, cmode2, streamCiopher)
        {
            cipherKeyHash = keyHash;
            cipherKey = cipherKeyHash;
            cipherHash = "";
        }

        /// <summary>
        /// SecureCipherPipe ctor with only key
        /// </summary>
        /// <param name="key"></param>
        /// <param name="streamCiopher"></param>
        public SecureCipherPipe(string key, bool streamCiopher = false)
            : this(key, CipherMode2.ECB, streamCiopher)
        {
            cipherKeyHash = key;
            cipherKey = cipherKeyHash;
            cipherHash = "";
        }

        public SecureCipherPipe(CipherPipe ciphPipe) : this()
        {
            if (ciphPipe != null)
            {
                this.inPipe = ciphPipe.InPipe;
                this.cipherKeyHash = ciphPipe.cipherKey;
                this.includeStremCiphers = ciphPipe.includeStremCiphers;
                this.cipherKey = ciphPipe.cipherKey;
                this.cipherHash = "";
                this.CMode = ciphPipe.CMode;
                this.CMode2 = ciphPipe.CMode2;
                this.encodeType = EncodingType.Base64; // default is base64, because it is the most common encoding type for encrypted binary data
                this.zType = ZipType.GZip; // default is GZip, because it is the most common zip type
            }
        }

        public SecureCipherPipe(SecureCipherPipe sCiphPipe) : this()
        {
            if (sCiphPipe != null)
            {
                this.inPipe = sCiphPipe.InPipe;
                this.cipherKeyHash = sCiphPipe.cipherKey;
                this.cipherKey = sCiphPipe.cipherKey;
                this.includeStremCiphers = sCiphPipe.includeStremCiphers;
                this.cipherHash = "";
                this.CMode = sCiphPipe.CMode;
                this.CMode2 = sCiphPipe.CMode2;
                this.encodeType = EncodingType.Base64; // default is base64, because it is the most common encoding type for encrypted binary data
                this.zType = ZipType.GZip; // default is GZip, because it is the most common zip type
            }
        }

        #endregion ctor SecureCipherPipe

        #region json

        /// <summary>
        /// ToJson 
        /// </summary>
        /// <returns>serialized string</returns>
        public override string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

        /// <summary>
        /// FromJson
        /// </summary>
        /// <param name="json">serialized json</param>
        /// <returns><see cref="SecureCipherPipe"/></returns>
        public new SecureCipherPipe FromJson(string json)
        {
            SecureCipherPipe pipe = JsonConvert.DeserializeObject<SecureCipherPipe>(json);
            if (pipe == null)
            {
                this.inPipe = pipe.InPipe;
                this.encodeType = pipe.EncodeType;
                this.zType = pipe.ZType;
                this.cipherKeyHash = pipe.cipherKeyHash;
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
        /// <param name="cmode2"></param>
        /// <returns>encrypted byte Array</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static byte[] EncryptBytesFast(byte[] inBytes, CipherEnum cipherAlgo,
            string secretKey, CipherMode2 cmode2)
        {
            if (string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException("seretkey");

            CryptParams cpParams = new CryptParams(cipherAlgo, secretKey, secretKey) { CMode2 = cmode2 };
            byte[] encryptBytes = inBytes;

            switch (cipherAlgo)
            {
                case CipherEnum.AesNet:
                    AesNet aesNet = new Block.AesNet(cpParams);
                    encryptBytes = aesNet.Encrypt(inBytes);
                    break;
                case CipherEnum.Des3Net:
                    Des3Net des3 = new Block.Des3Net(cpParams);
                    encryptBytes = des3.Encrypt(inBytes);
                    break;
                case CipherEnum.Rsa:
                    AsymmetricCipherKeyPair keyPair = Asymmetric.Rsa.GetRsaKeyPair(Constants.RSA_PUB, Constants.RSA_PRV);
                    // encryptBytes = Asymmetric.Rsa.Encrypt(inBytes, keyPair);
                    encryptBytes = Asymmetric.Rsa.EncryptWithPrivate(inBytes, keyPair);
                    break;
                case CipherEnum.ZenMatrix:
                    encryptBytes = (new Block.ZenMatrix(secretKey, secretKey, false)).Encrypt(inBytes, true);
                    break;
                case CipherEnum.ZenMatrix2:
                    encryptBytes = (new Block.ZenMatrix2(secretKey, secretKey, false)).Encrypt(inBytes);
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
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    encryptBytes = new Stream.StreamCipherBC(cpParams, true).Encrypt(inBytes);
                    break;

                case CipherEnum.AesCcm:
                case CipherEnum.AesGcm:
                case CipherEnum.Ascon:
                case CipherEnum.AsconAead128:
                case CipherEnum.ChachaPoly:
                    // case CipherEnum.Ff3_1Fpe: 
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    Aead.AeadCipher aeadCipher = new Aead.AeadCipher(cipherAlgo, cpParams.CipherParameters, true);
                    encryptBytes = aeadCipher.Encrypt(inBytes);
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
                    Wrap.WrapCipher wrapCipher = new Wrap.WrapCipher(cipherAlgo, cpParams.CipherParameters, true);
                    encryptBytes = wrapCipher.Encrypt(inBytes);
                    break;

                default:
                    if (cipherAlgo != CipherEnum.XTea)
                    {
                        CryptBounceCastle cryptBounceCastle = new CryptBounceCastle(cpParams, true);
                        encryptBytes = cryptBounceCastle.Encrypt(inBytes);
                    }
                    else
                    {
                        BlockCipherBC bbc = new BlockCipherBC(cpParams, true);
                        encryptBytes = bbc.Encrypt(inBytes);
                    }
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
        /// <returns>decrypted byte Array</returns>
        public static byte[] DecryptBytesFast(byte[] cipherBytes, CipherEnum cipherAlgo,
            string secretKey, CipherMode2 cmode2)
        {
            if (string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException("seretkey");

            // bool sameKey = true;
            CryptParams cpParams = new CryptParams(cipherAlgo, secretKey, secretKey) { CMode2 = cmode2 };
            byte[] decryptBytes = cipherBytes;
            byte[] hashbytes = new byte[8];
            byte[] hashed = System.Text.Encoding.UTF8.GetBytes(secretKey);

            switch (cipherAlgo)
            {
                case CipherEnum.AesNet:
                    AesNet aesNet = new Block.AesNet(cpParams);
                    decryptBytes = aesNet.Decrypt(cipherBytes);
                    break;
                case CipherEnum.Des3Net:
                    Des3Net des3 = new Block.Des3Net(cpParams);
                    decryptBytes = des3.Decrypt(cipherBytes);
                    break;
                case CipherEnum.Rsa:
                    AsymmetricCipherKeyPair keyPair = Asymmetric.Rsa.GetRsaKeyPair(Constants.RSA_PUB, Constants.RSA_PRV);
                    // decryptBytes = Asymmetric.Rsa.DecryptWithPrivate(cipherBytes, keyPair);
                    decryptBytes = Asymmetric.Rsa.Decrypt(cipherBytes, keyPair);
                    break;
                case CipherEnum.ZenMatrix:
                    decryptBytes = (new Block.ZenMatrix(secretKey, secretKey, false)).Decrypt(cipherBytes);
                    break;
                case CipherEnum.ZenMatrix2:
                    decryptBytes = (new Block.ZenMatrix2(secretKey, secretKey, false)).Decrypt(cipherBytes);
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
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    decryptBytes = new Stream.StreamCipherBC(cpParams, false).Decrypt(cipherBytes);
                    break;

                case CipherEnum.AesCcm:
                case CipherEnum.AesGcm:
                case CipherEnum.Ascon:
                case CipherEnum.AsconAead128:
                case CipherEnum.ChachaPoly:
                    // case CipherEnum.Ff3_1Fpe: 
                    cpParams = new CryptParams(cipherAlgo, secretKey, secretKey);
                    Aead.AeadCipher aeadCipher = new Aead.AeadCipher(cipherAlgo, cpParams.CipherParameters, false);
                    decryptBytes = aeadCipher.Decrypt(cipherBytes);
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
                    Wrap.WrapCipher wrapCipher = new Wrap.WrapCipher(cipherAlgo, cpParams.CipherParameters, false);
                    decryptBytes = wrapCipher.Decrypt(cipherBytes);
                    break;

                default:
                    if (cipherAlgo != CipherEnum.XTea)
                    {
                        Block.CryptBounceCastle cryptBounceCastle = new Block.CryptBounceCastle(cpParams, true);
                        decryptBytes = cryptBounceCastle.Decrypt(cipherBytes);
                    }
                    else
                    {
                        Block.BlockCipherBC bbc = new Block.BlockCipherBC(cpParams, false);
                        decryptBytes = bbc.Decrypt(cipherBytes);
                    }
                    break;
            }


            return EnDeCodeHelper.GetBytesTrimNulls(decryptBytes);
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
        /// <param name="cmode2"></param>
        /// <returns>encrypted generic type</returns>
        /// <exception cref="CException">is thrown on unknown type</exception>
        public static TRet EncrpytT<TRet, TIn>(TIn tinSource, string cryptKey, CipherMode2 cmode2)
        {
            byte[] stringBytes = new List<byte>().ToArray();
            // construct symmetric cipher pipeline with cryptKey and cmode2
            SecureCipherPipe cipherPipe = new SecureCipherPipe(cryptKey, cmode2, false);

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

            // zip GZ
            byte[] zippedBytes = ZipType.GZip.Zip(stringBytes);
            // encrypt in a marry go round way
            byte[] encryptedBytes = cipherPipe.MerryGoRoundEncrpyt(zippedBytes, cryptKey, cmode2);
            // encode after encryption pipe
            String encryptedString = EncodingType.Base64.GetEnCoder().Encode(encryptedBytes);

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
        /// <param name="cmode2"></param>
        /// <returns>Decrypted generic TRet</returns>
        /// <exception cref="CException">is thrown on unknown type</exception>
        public static TRet DecrpytT<TRet, TIn>(TIn tinSource, string cryptKey, CipherMode2 cmode2)
        {
            byte[] stringBytes = new List<byte>().ToArray();
            // create symmetric cipher pipe for decryption with crypt key and pass pipeString as out param
            SecureCipherPipe cPipe = new SecureCipherPipe(cryptKey, cmode2, false);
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
            byte[] cipherBytes = EncodingType.Base64.GetEnCoder().Decode(incomingEncoded);
            // staged decryption of bytes
            byte[] intermediatBytes = cPipe.DecrpytRoundGoMerry(cipherBytes, cryptKey, cmode2);
            // Unzip after if necessary
            byte[] decryptedBytes = ZipType.GZip.Unzip(intermediatBytes);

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
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns>encrypted byte[]</returns>
        public virtual byte[] MerryGoRoundEncrpyt(byte[] inBytes, string secretKey, CipherMode2 cmode2)
        {
            if (InPipe == null || inPipe.Length == 0)   // return immideate, when zero round cipher merry go round
                return inBytes;

            cipherKeyHash = string.IsNullOrEmpty(secretKey) ? secretKey : secretKey;
            if (cipherKeyHash.Length > 31)
                cipherKeyHash = cipherKeyHash.Substring(0, 32);
            CMode2 = cmode2;

            int merry = 0;
            byte[] encryptedBytes = new byte[inBytes.Length];
            foreach (CipherEnum cipher in InPipe)
            {
                string cipherHashKey = secureHashes[merry % (this.inPipe.Length)].Hash(cipherKeyHash);
                if ((++merry) > ((this.inPipe.Length) - 1)) merry = 0;

                encryptedBytes = EncryptBytesFast(inBytes, cipher, cipherHashKey, CMode2);
                inBytes = encryptedBytes;
            }

            return encryptedBytes;
        }

        /// <summary>
        /// DecrpytRoundGoMerry against clock turn -
        /// starts merry to turn arround from right to left against clock hour cycle 
        /// </summary>
        /// <param name="cipherBytes">encrypted byte array</param>
        /// <param name="secretKey">user secret key, normally email address</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns><see cref="T:byte[]"/> plain bytes</returns>
        public virtual byte[] DecrpytRoundGoMerry(byte[] cipherBytes, string secretKey, CipherMode2 cmode2)
        {
            if (OutPipe == null || OutPipe.Length == 0) // when 0 rounds carusell, return immideate inBytes
                return cipherBytes;

            cipherKeyHash = string.IsNullOrEmpty(secretKey) ? cipherKeyHash : secretKey;
            if (cipherKeyHash.Length > 31)
                cipherKeyHash = cipherKeyHash.Substring(0, 32);
            CMode2 = cmode2;
            int merry = this.inPipe.Length - 1;

            byte[] decryptedBytes = new byte[cipherBytes.Length];
            foreach (CipherEnum cipher in OutPipe)
            {
                string cipherHashKey = secureHashes[merry % (this.inPipe.Length)].Hash(cipherKeyHash);
                if ((--merry) < 0) merry = this.inPipe.Length - 1;

                decryptedBytes = DecryptBytesFast(cipherBytes, cipher, cipherHashKey, cmode2);
                cipherBytes = decryptedBytes;
            }

            return decryptedBytes;
        }


        /// <summary>
        /// EncrpytTextGoRounds encrypts text with cipher pipe pipeline
        /// </summary>
        /// <param name="inString">plain text to encrypt</param>
        /// <param name="cryptKey">prviate key for encryption</param>
        /// <param name="cmode2"></param>
        /// <returns>UTF9 emcoded encrypted string without binary data</returns>
        public virtual string EncrpytTextGoRounds(string inString, string cryptKey, CipherMode2 cmode2)
        {
            cipherKeyHash = (string.IsNullOrEmpty(cryptKey)) ? cipherKeyHash : cryptKey;

            // Transform string to bytes
            // byte[] inBytes = EnDeCodeHelper.GetBytesFromString(inString);
            byte[] inBytes = System.Text.Encoding.UTF8.GetBytes(inString);
            // zip if requested
            byte[] zippedBytes = (ZType != ZipType.None) ? ZType.Zip(inBytes) : inBytes;

            // now encrypt with pipe
            byte[] encryptedBytes = MerryGoRoundEncrpyt(zippedBytes, cipherKeyHash, CMode2);

            // Encode pipes by encodingType, e.g. base64, uu, hex16, ...
            string encrypted = encodeType.GetEnCoder().Encode(encryptedBytes);

            return encrypted;
        }


        /// <summary>
        /// decrypt encoded encrypted text
        /// </summary>
        /// <param name="cryptedEncodedMsg">encoded encrypted ASCII string</param>
        /// <param name="cryptKey">prviate key for encryption</param>
        /// <param name="cmode2"></param>
        /// <returns>decrypted UTF8 string, containing no binary data</returns>
        public virtual string DecryptTextRoundsGo(string cryptedEncodedMsg, string cryptKey, CipherMode2 cmode2)
        {

            cipherKeyHash = (string.IsNullOrEmpty(cryptKey)) ? cipherKeyHash : cryptKey;

            // Decoded encoded bytes first, if necessary
            byte[] cipherBytes = (encodeType != EncodingType.None) ?
                encodeType.GetEnCoder().Decode(cryptedEncodedMsg) :
                System.Text.Encoding.UTF8.GetBytes(cryptedEncodedMsg);


            // perform multi crypt pipe stages
            byte[] intermediatBytes = DecrpytRoundGoMerry(cipherBytes, cipherKeyHash, CMode2);
            // Unzip after all, if it's necessary
            byte[] decryptedBytes = (ZType != ZipType.None) ? ZType.Unzip(intermediatBytes) : intermediatBytes;

            string decrypted = System.Text.Encoding.UTF8.GetString(decryptedBytes);

            // find first \0 = NULL char in string and truncate all after first \0 apperance in string
            // while (decrypted[decrypted.Length - 1] == '\0')
            //    decrypted = decrypted.Substring(0, decrypted.Length - 1);

            return decrypted;
        }


        public virtual byte[] EncrpytGoRounds(byte[] inBytes, string secretKey, CipherMode2 cmode2)
        {
            cipherKeyHash = (string.IsNullOrEmpty(secretKey)) ? cipherKeyHash : secretKey;
            CMode2 = cmode2;

            // zip if requested
            byte[] zippedBytes = zType.Zip(inBytes);
            // encrypt in a marry go round way
            return MerryGoRoundEncrpyt(zippedBytes, cipherKeyHash, cmode2);
        }


        public virtual byte[] DecrpytRoundsGo(byte[] cipherBytes, string secretKey, CipherMode2 cmode2)
        {
            cipherKeyHash = (string.IsNullOrEmpty(secretKey)) ? cipherKeyHash : secretKey;
            CMode2 = cmode2;

            // perform multi crypt pipe stages
            byte[] intermediatBytes = DecrpytRoundGoMerry(cipherBytes, cipherKeyHash, cmode2);
            // Unzip after if necessary
            byte[] decryptedBytes = ZType.Unzip(intermediatBytes);

            return decryptedBytes;
        }


        public virtual byte[] EncryptEncodeBytes(byte[] inBytes, string secretKey, CipherMode2 cmode2)
        {
            cipherKeyHash = (string.IsNullOrEmpty(secretKey)) ? cipherKeyHash : secretKey;
            CMode2 = cmode2;

            // zip if requested
            byte[] zippedBytes = (ZType != ZipType.None) ? ZType.Zip(inBytes) : inBytes;
            // now encrypt with pipe
            byte[] outBytes = MerryGoRoundEncrpyt(zippedBytes, cipherKeyHash, CMode2);
            // encode after encryption pipe
            if (encodeType == EncodingType.None)
                return outBytes;

            return System.Text.Encoding.UTF8.GetBytes(encodeType.GetEnCoder().Encode(outBytes));
        }

        public virtual byte[] DecodeDecrpytBytes(byte[] encodedBytes, string secretKey, CipherMode2 cmode2)
        {
            cipherKeyHash = (string.IsNullOrEmpty(secretKey)) ? cipherKeyHash : secretKey;
            CMode2 = cmode2;

            // Decoded encoded bytes first, if necessary
            byte[] cipherBytes = (encodeType != EncodingType.None) ?
                encodeType.GetEnCoder().Decode(System.Text.Encoding.UTF8.GetString(encodedBytes)) :
                encodedBytes;
            // perform multi crypt pipe stages
            byte[] intermediatBytes = DecrpytRoundGoMerry(cipherBytes, cipherKeyHash, CMode2);
            // Unzip after all, if it's necessary
            byte[] decryptedBytes = (ZType != ZipType.None) ? ZType.Unzip(intermediatBytes) : intermediatBytes;

            return decryptedBytes;
        }



        /// <summary>
        /// Multi functional 
        /// <see cref="EncryptEncodeBytes(byte[], string, CipherMode2)"/>
        /// <see cref="DecodeDecrpytBytes(byte[], string, CipherMode2)"/>
        /// </summary>
        /// <param name="inBytes">incoming bytes</param>
        /// <param name="secretKey">user private key</param>
        /// <param name="directionDecrypt">true for decryption, false for encryption</param>        
        /// <param name="cmode2"></param>
        /// <returns>transformed byte array</returns>
        public virtual byte[] CryptCodeBytes(byte[] inBytes, string secretKey,
            bool directionDecrypt, CipherMode2 cmode2)
        {
            return (!directionDecrypt) ?
                EncryptEncodeBytes(inBytes, secretKey, cmode2) :
                DecodeDecrpytBytes(inBytes, secretKey, cmode2);
        }


        #endregion multiple rounds en-de-cryption


    }


}
