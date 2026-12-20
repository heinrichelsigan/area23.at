using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using System;

namespace Area23.At.Framework.Library.Crypt.Cipher.Wrap
{

    /// <summary>
    /// Wrap Cipher reroutes static en- / decrypt
    /// </summary>
    public class WrapCipher : IWrapper
    {

        internal ParamStruct paramS;

        protected bool forWrap = true, initialised = false;

        internal IWrapper wrapEngine;

        internal CipherEnum wrapCipherEnum;

        int blockSize = 8;


        public string AlgorithmName => wrapEngine.AlgorithmName;

        public void Init(bool forWrapping, ICipherParameters parameters)
        {
            forWrap = forWrapping;
            ParamStruct paramSt = CryptHelper.GetKeyIvParams(parameters);
            paramS = paramSt;
            initialised = true;
        }


        public WrapCipher(CipherEnum cipher, ICipherParameters parameters, bool forWrapping)
        {
            wrapCipherEnum = cipher;
            SetCipherParamsForWrapping(cipher, parameters, forWrapping);
        }


        public void SetCipherParamsForWrapping(CipherEnum cipher, ICipherParameters parameters, bool forWrapping = true)
        {
            wrapCipherEnum = cipher;
            ParamStruct paramSt = CryptHelper.GetKeyIvParams(parameters);
            paramS = paramSt;
            blockSize = 8;

            switch (cipher)
            {
                case CipherEnum.AesWrapPad:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 16, 4);
                    wrapEngine = new AesWrapPadEngine(); break;
                case CipherEnum.AriaWrapPad:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 16, 4);
                    wrapEngine = new AriaWrapPadEngine(); break;
                case CipherEnum.CamelliaWrap:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 16, 8);
                    wrapEngine = new CamelliaWrapEngine(); break;
                case CipherEnum.Des3Wrap:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 16, 8);
                    wrapEngine = new DesEdeWrapEngine(); break;
                case CipherEnum.DstuWrap:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 32, 16);
                    blockSize = 128;
                    wrapEngine = new Dstu7624WrapEngine(blockSize); break;
                case CipherEnum.RC2Wrap:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 16, 8);
                    wrapEngine = new RC2WrapEngine(); break;
                case CipherEnum.Rfc3394Wrap:
                    IBlockCipher skipJackCipher = new SkipjackEngine();
                    wrapEngine = new Rfc3394WrapEngine(skipJackCipher);
                    break;
                case CipherEnum.Rfc3211Wrap:
                    IBlockCipher twoFishCipher = new TwofishEngine();
                    wrapEngine = new Rfc3211WrapEngine(twoFishCipher);
                    break;
                case CipherEnum.Rfc5649Wrap:
                    IBlockCipher aesBlockCipher = new AesEngine();
                    wrapEngine = new Rfc5649WrapEngine(aesBlockCipher);
                    break;
                case CipherEnum.SeedWrap:
                    paramSt = CryptHelper.GetKeyIvParams(parameters, 16, 8);
                    wrapEngine = new SeedWrapEngine(); break;
                default:
                    throw new System.Exception("Unsupported wrap cipher");
            }

            paramS = paramSt;

            if (cipher == CipherEnum.DstuWrap || (!forWrapping && cipher == CipherEnum.Des3Wrap))
                wrapEngine.Init(forWrapping, paramSt.keyParameter);
            else
                wrapEngine.Init(forWrapping, paramSt.CipherParameters);

        }


        /// <summary>
        /// Wraps plainData to wrapped data
        /// </summary>
        /// <param name="cipher"><see cref="CipherEnum" /></param>
        /// <param name="parameters"><see cref="ICipherParameters" /></param>
        /// <param name="plainData">plain bytes data</param>
        /// <returns>wrapped data</returns>
        /// <exception cref="Exception"></exception>
        public byte[] Encrypt(CipherEnum cipher, ICipherParameters parameters, byte[] plainData)
        {
            if (wrapEngine == null || !initialised)
                SetCipherParamsForWrapping(cipher, parameters, true);
            return Encrypt(plainData);
        }

        /// <summary>
        /// Unwraps wrapped data to plain data
        /// </summary>
        /// <param name="cipher"></param>
        /// <param name="parameters"></param>
        /// <param name="wrappedData"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public byte[] Decrypt(CipherEnum cipher, ICipherParameters parameters, byte[] cipherData)
        {
            if (wrapEngine == null || !initialised)
                SetCipherParamsForWrapping(cipher, parameters, false);
            return Decrypt(cipherData);
        }


        public byte[] Encrypt(byte[] plainData)
        {
            if (wrapEngine == null || !initialised)
                throw new CException("WrapCipher.Encrypt: wrapEngine not initialized");

            int restlen = (blockSize - (plainData.Length % blockSize));
            int fullLen = (restlen < blockSize) ? (plainData.Length + restlen) : plainData.Length;
            byte[] unwrapped = new byte[fullLen];
            if (fullLen > plainData.Length)
            {
                unwrapped = plainData.FillWithZeros(fullLen);
            }

            byte[] wrapped = wrapEngine.Wrap(unwrapped, 0, fullLen);

            return wrapped;
        }


        public byte[] Decrypt(byte[] cipherData)
        {
            if (wrapEngine == null || !initialised)
                throw new CException("WrapCipher.Decrypt: wrapEngine not initialized");

            int restlen = (blockSize - (cipherData.Length % blockSize));
            int fullLen = (restlen < blockSize) ? (cipherData.Length + restlen) : cipherData.Length;
            byte[] wrappedData = new byte[fullLen];
            if (fullLen > cipherData.Length)
            {
                wrappedData = cipherData.FillWithZeros(fullLen);
            }

            byte[] unwrapped = new byte[fullLen];
            try
            {
                unwrapped = wrapEngine.Unwrap(cipherData, 0, cipherData.Length);
            }
            catch (Exception exWrap)
            {
                Area23Log.LogOriginMsgEx("WrapCipher", $"{exWrap.GetType()} in Decryot / (Unwrap:", exWrap, 2);
                unwrapped = wrapEngine.Unwrap(wrappedData, 0, cipherData.Length);
            }

            return EnDeCodeHelper.GetBytesTrimNulls(unwrapped);
        }


        public byte[] Wrap(byte[] input, int inOff, int length)
        {
            if (forWrap)
            {
                return wrapEngine.Wrap(input, inOff, length);
            }
            else
            {
                return wrapEngine.Unwrap(input, inOff, length);
            }
        }

        public byte[] Unwrap(byte[] input, int inOff, int length)
        {
            if (!forWrap)
            {
                return wrapEngine.Unwrap(input, inOff, length);
            }
            else
            {
                return wrapEngine.Wrap(input, inOff, length);
            }
        }


    }

}
