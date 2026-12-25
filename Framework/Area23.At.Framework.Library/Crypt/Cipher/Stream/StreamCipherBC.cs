using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Area23.At.Framework.Library.Crypt.Cipher;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;
using System;

namespace Area23.At.Framework.Library.Crypt.Cipher.Stream
{


    /// <summary>
    /// StreamCipherBC class to perform all StreamCiphers
    /// </summary>
    public class StreamCipherBC : IStreamCipher
    {

        #region fields and properties

        protected internal bool initialised = false, encryption;

        /// <summary>
        /// Base symmetric key block cipher interface, contains at runtime block cipher instance to constructor
        /// </summary>
        public IStreamCipher CryptoStreamCipher { get; private set; }

        public ICipherParameters StreamCipherParameters { get; private set; }

        #endregion fields and properties

        #region IStreamCipher interface imlementation

        public string AlgorithmName => CryptoStreamCipher.AlgorithmName;

        public void Reset() => CryptoStreamCipher.Reset();

        public void Init(bool forEncryption, ICipherParameters parameters)
        {
            if (!(parameters is KeyParameter) && !(parameters is ParametersWithIV))
                throw new ArgumentException("only KeyParameter or ParametersWithIV expected.", nameof(parameters));

            encryption = forEncryption;
            CryptoStreamCipher.Init(forEncryption, parameters);
            initialised = true;
        }

        /// <summary>encrypt/decrypt a single byte returning the result.</summary>
        /// <param name="input">the byte to be processed.</param>
        /// <returns>the result of processing the input byte.</returns>
        public byte ReturnByte(byte input) => CryptoStreamCipher.ReturnByte(input);

        public void ProcessBytes(byte[] input, int inOff, int length, byte[] output, int outOff)
        {
            output = new byte[input.Length];
            int i = inOff, j = outOff;
            for (i = inOff; i < (inOff + length); i++)
            {
                output[j++] = CryptoStreamCipher.ReturnByte(input[i]);
            }
        }

        public void ProcessBytes(ReadOnlySpan<byte> input, Span<byte> output)
        {
            output = new byte[input.Length];
            for (int i = 0; i < input.Length; i++)
            {
                output[i] = ReturnByte(input[i]);
            }
        }

        #endregion IStreamCipher interface imlementation

        /// <summary>
        /// StreamCipherBC constructor with <see cref="CryptParams"/> as argument
        /// </summary>
        /// <param name="cryptParams"><see cref="CryptParams"/></param>
        /// <exception cref="ArgumentException"></exception>
        public StreamCipherBC(CryptParams cryptParams)
        {
            switch (cryptParams.Cipher)
            {
                case CipherEnum.ChaCha:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(32, 8, false);
                    CryptoStreamCipher = new ChaChaEngine();
                    break;
                case CipherEnum.ChaCha7539:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(32, 12);
                    CryptoStreamCipher = new ChaCha7539Engine();
                    break;
                case CipherEnum.XChaCha20:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(32, 24);
                    CryptoStreamCipher = new XChaCha20Engine();
                    break;
                case CipherEnum.HC128:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(16, 16);
                    CryptoStreamCipher = new HC128Engine();
                    break;
                case CipherEnum.HC256:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(32, 16);
                    CryptoStreamCipher = new HC256Engine();
                    break;
                case CipherEnum.Isaac:
                    StreamCipherParameters =
                        cryptParams.SetCipherParameters(true);
                    CryptoStreamCipher = new IsaacEngine();
                    break;
                case CipherEnum.RC4:
                    StreamCipherParameters =
                        cryptParams.SetCipherParameters(true);
                    CryptoStreamCipher = new RC4Engine();
                    break;
                case CipherEnum.Salsa20:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(32, 8, false);
                    CryptoStreamCipher = new Salsa20Engine();
                    break;
                case CipherEnum.XSalsa20:
                    StreamCipherParameters = cryptParams.SetKeyIvLen(32, 24, false);
                    CryptoStreamCipher = new XSalsa20Engine();
                    break;
                case CipherEnum.Vmpc: // VmpcK 
                    StreamCipherParameters = cryptParams.SetKeyIvLen(64, 16, false);
                    CryptoStreamCipher = new VmpcEngine();
                    break;
                case CipherEnum.VmpcKsa3: // VmpcK 
                    StreamCipherParameters = cryptParams.SetKeyIvLen(64, 16, false);
                    // StreamCipherParameters = cryptParams.SetCipherParameters(false);
                    CryptoStreamCipher = new VmpcKsa3Engine();
                    break;
                default:
                    ArgumentException argEx = new ArgumentException($"Invalid CipherEnum {cryptParams.Cipher} in cryptParams",
                        "cryptParams");
                    Area23Log.LogOriginMsgEx("StreamCipherBC", $"Invalid CipherEnum {cryptParams.Cipher} in cryptParams", argEx);
                    throw argEx;
            }
        }

        /// <summary>
        /// StreamCipherBC constructor <see cref="StreamCipherBC"/>
        /// </summary>
        /// <param name="cparams">CryptParams</param>
        /// <param name="encrytion">true for encrytion, false for decrytion</param>
        public StreamCipherBC(CryptParams cparams, bool encrytion = true) : this(cparams)
        {

            if (CryptoStreamCipher == null)
            {
                ;
            }
            // StreamCipherParameters = cparams.CipherParameters;
            Init(encrytion, StreamCipherParameters);
        }

        /// <summary>
        /// generic Encryt for<see cref="StreamCipherBC"/>
        /// </summary>
        /// <param name="plainData">lain data bytes</param>
        /// <returns>ciher data bytes</returns>
        public byte[] Encrypt(byte[] plainData)
        {
            byte[] cipherData = new byte[plainData.Length];
            for (int j = 0; j < plainData.Length; j++)
            {
                cipherData[j] = ReturnByte(plainData[j]);
            }

            return cipherData;
        }

        /// <summary>
        /// generic Decryt for <see cref="StreamCipherBC"/>
        /// </summary>
        /// <param name="cipherData">encryted ciher data<see cref="T:byte[]"/></param>
        /// <returns>lain data  data <see cref="T:byte[]"/></returns>
        public byte[] Decrypt(byte[] cipherData)
        {
            byte[] plainData = new byte[cipherData.Length];
            for (int j = 0; j < cipherData.Length; j++)
            {
                plainData[j] = ReturnByte(cipherData[j]);
            }

            return plainData;
        }
    }

}