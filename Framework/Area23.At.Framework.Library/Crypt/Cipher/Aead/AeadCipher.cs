using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Cms;
using System.Text;

namespace Area23.At.Framework.Library.Crypt.Cipher.Aead
{
    
    /// <summary>
    /// Aead generic cipher that reroutes static encrypt / decrypt
    /// </summary>
    public class AeadCipher
    {
        
        static char[] alfaBetaGammaDelta = ((string)("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz._@!:#$'´` \\\t\r\n\"")).ToCharArray();
        
        /// <summary>
        /// Encrypt 
        /// </summary>
        /// <param name="cipher"></param>
        /// <param name="parameters"></param>
        /// <param name="plainTextData"></param>
        /// <returns>encrypted bytes</returns>
        /// <exception cref="Exception"></exception>
        public static byte[] Encrypt(CipherEnum cipher, ICipherParameters parameters, byte[] plainTextData)
        {
            switch (cipher)
            {
                case CipherEnum.AesCcm:
                    return CcmGcmAeadCipher.ccmAEADNoPaddingEncrypt(parameters, plainTextData);
                case CipherEnum.AesGcm:
                    return CcmGcmAeadCipher.gcmAEADEncrypt(parameters, plainTextData);
                case CipherEnum.Ascon:
                    return AsconAeadCipher.asconAEADEncrypt(parameters, plainTextData);
                case CipherEnum.AsconAead128:
                    return AsconAeadCipher.asconAEAD128Encrypt(parameters, plainTextData);
                case CipherEnum.ChachaPoly:
                    return ChaChaPoly.chacha20poly1305AEADEncrypt(parameters, plainTextData);
                // case CipherEnum.Ff3_1Fpe:
                //     char[] plainTextChars = Encoding.UTF8.GetString(plainTextData).ToCharArray();
                // char[] encryptedChars = FF3_1_FPE.ff3_1FPEEncrypt(parameters, alfaBetaGammaDelta, plainTextChars);
                // return Encoding.UTF8.GetBytes(encryptedChars);
                default:
                    throw new System.Exception("Unsupported AEAD cipher");
            }
            
        }

        /// <summary>
        /// Decrypt
        /// </summary>
        /// <param name="cipher"></param>
        /// <param name="parameters"></param>
        /// <param name="cipherTextData"></param>
        /// <returns>plain decrypted bytes</returns>
        /// <exception cref="Exception"></exception>
        public static byte[] Decrypt(CipherEnum cipher, ICipherParameters parameters, byte[] cipherTextData)
        {
            switch (cipher)
            {
                case CipherEnum.AesCcm:
                    return CcmGcmAeadCipher.ccmAEADNoPaddingDecrypt(parameters, cipherTextData);
                case CipherEnum.AesGcm:
                    return CcmGcmAeadCipher.gcmAEADDecrypt(parameters, cipherTextData);
                case CipherEnum.Ascon:
                    return AsconAeadCipher.asconAEADDecrypt(parameters, cipherTextData);
                case CipherEnum.AsconAead128:
                    return AsconAeadCipher.asconAEAD128Decrypt(parameters, cipherTextData);
                case CipherEnum.ChachaPoly:
                    return ChaChaPoly.chacha20poly1305AEADDecrypt(parameters, cipherTextData);
                // case CipherEnum.Ff3_1Fpe:
                // char[] cipherTextChars = Encoding.UTF8.GetString(cipherTextData).ToCharArray();            
                // char[] decryptedChars = FF3_1_FPE.ff3_1FPEDecrypt(parameters, alfaBetaGammaDelta, cipherTextChars);
                // return Encoding.UTF8.GetBytes(decryptedChars);
                default:
                    throw new System.Exception("Unsupported AEAD cipher");
            }
        }

    }
}
