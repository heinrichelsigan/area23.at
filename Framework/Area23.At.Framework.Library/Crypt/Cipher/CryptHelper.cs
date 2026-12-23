using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Area23.At.Framework.Library.Crypt.Cipher
{


    /// <summary>
    /// static class CryptHelper provides static helper methods for encryption / decryption
    /// </summary>
    public static class CryptHelper
    {

        #region GetUserKeyBytes

        /// <summary>
        /// PrivateUserKey, helper to double private secret key to get a longer byte[]
        /// </summary>
        /// <param name="secretKey">users private secret key</param>
        /// <returns>doubled concatendated string of secretKey</returns>
        [Obsolete("PrivateUserKey(string secretKey) is obsolete.", false)]
        internal static string PrivateUserKey(string secretKey)
        {
            return string.IsNullOrEmpty(secretKey) ? Constants.AUTHOR_EMAIL : secretKey;
        }

        /// <summary>
        /// PrivateKeyWithUserHash, helper to double private secret key with hash
        /// </summary>
        /// <param name="secKey">users private secret key</param>
        /// <param name="hashedKey">users private secret key hash</param>
        /// <returns>doubled concatendated string of (secretKey + hash)</returns>
        /// <exception cref="ArgumentNullException"></exception>
        [Obsolete("PrivateKeyWithUserHash((string secKey, string hashedKey) is obsolete.", false)]
        internal static string PrivateKeyWithUserHash(string secKey, string hashedKey)
        {
            if (string.IsNullOrEmpty(secKey))
                throw new ArgumentNullException("secKey");

            string usrHash = string.IsNullOrEmpty(hashedKey) ? EnDeCodeHelper.KeyToHex(secKey) : hashedKey;

            return string.Concat(secKey, usrHash);
        }


        /// <summary>
        /// PrivateKeyWithUserHash, helper to hash merge private user key with hash
        /// </summary>
        /// <param name="key">users private key</param>
        /// <param name="keyHash">key hash</param>
        /// <param name="merge">do merge</param>
        /// <returns>doubled concatendated string of (secretKey + hash)</returns>
        /// <exception cref="ArgumentNullException"></exception>        
        internal static byte[] KeyUserHashBytes(string key, string keyHash, bool merge = true, int keyLen = 32) =>
                                KeyHashBytes(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(keyHash), merge);

        /// <summary>
        /// KeyHashBytes
        /// </summary>
        /// <param name="keyBytes">private key bytes</param>
        /// <param name="hashBytes">key hash bytes</param>
        /// <param name="merge">do merge</param>
        /// <returns>doubled concatendated string of (secretKey + hash)</returns>
        internal static byte[] KeyHashBytes(byte[] keyBytes, byte[] hashBytes, bool merge = true, int keyLen = -1)
        {
            if (keyBytes == null || keyBytes.Length == 0)
                throw new ArgumentNullException("keyBytes");

            if (hashBytes == null || hashBytes.Length == 0)
                throw new ArgumentNullException("hashBytes");

            int ob = 0;
            byte[] obyt = new byte[ob];
            List<Byte> outBytes = new List<byte>();

            if (!merge)
            {
                outBytes = keyBytes.TarBytes(hashBytes).ToList<byte>();
            }
            else
            {
                for (int kb = 0, hb = 0; ob < (keyBytes.Length + hashBytes.Length); ob = outBytes.Count)
                {
                    ob = outBytes.Count;
                    if (kb < keyBytes.Length)
                        outBytes.Add(keyBytes[kb++]);
                    if (hb < hashBytes.Length)
                        outBytes.Add(hashBytes[hb++]);

                    if (hb < hashBytes.Length)
                        outBytes.Add(hashBytes[hashBytes.Length - hb]);
                    hb++;
                    if (kb < keyBytes.Length)
                        outBytes.Add(keyBytes[keyBytes.Length - kb]);
                    kb++;
                }
            }

            ob = outBytes.Count;
            if (keyLen < 0 || ob < keyLen)
            {
                keyLen = outBytes.Count;
            }
            obyt = new byte[keyLen];
            Array.Copy(outBytes.ToArray(), 0, obyt, 0, keyLen);

            return obyt;
        }

        public static byte[] GetKeyBytesSingle(string keyHash, int keyLen = 16) => GetKeyBytesSingle(Encoding.UTF8.GetBytes(keyHash), keyLen);


        public static byte[] GetKeyBytesSingle(byte[] keyBytes, int keyLen = 16)
        {
            if (keyBytes == null || keyBytes.Length == 0)
                throw new ArgumentNullException("keyBytes");

            byte[] outBytes = new byte[keyLen];
            for (int kb = 0; kb < keyLen; kb++)
                outBytes[kb] = (byte)0;

            if (keyBytes.Length >= keyLen)
                Array.Copy(keyBytes, 0, outBytes, 0, keyLen);
            else
                Array.Copy(keyBytes, 0, outBytes, 0, keyBytes.Length);

            return outBytes;
        }


        public static byte[] GetKeyBytesSimple(string key, string keyHash, int keyLen = 16)
        {
            if (string.IsNullOrEmpty(key))
            {
                if (string.IsNullOrEmpty(keyHash))
                    throw new ArgumentNullException("key");
                else
                {
                    key = keyHash;
                    keyHash = string.Empty;
                }
            }


            byte[] outBytes = new byte[keyLen];
            for (int kb = 0; kb < keyLen; kb++)
                outBytes[kb] = (byte)0;

            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] hashBytes = Encoding.UTF8.GetBytes(keyHash);
            byte[] keyHashBytes = keyBytes.TarBytes(hashBytes);

            if (keyHashBytes.Length >= keyLen)
                Array.Copy(keyHashBytes, 0, outBytes, 0, keyLen);
            else
                Array.Copy(keyHashBytes, 0, outBytes, 0, keyHashBytes.Length);

            return outBytes;
        }



        /// <summary>
        /// GetUserKeyBytes gets symmetric chiffre private byte[KeyLen] encryption / decryption key
        /// </summary>
        /// <param name="key">user key, default email address</param>
        /// <param name="keyHash">user hash</param>        
        /// <param name="keyLen">length of user key bytes, maximum length <see cref="Constants.MAX_KEY_LEN"/></param> 
        /// <returns>Array of byte with length KeyLen</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static byte[] GetUserKeyBytes(string key, string keyHash, int keyLen = 32) =>
                                GetKeyHashBytes(
                                    Encoding.UTF8.GetBytes(key),
                                    string.IsNullOrEmpty(keyHash) ? new byte[0] : Encoding.UTF8.GetBytes(keyHash),
                                    keyLen);


        public static byte[] GetKeyHashBytes(byte[] keyBytes, byte[] hashBytes, int keyLen = 32)
        {
            if (keyBytes == null || keyBytes.Length == 0)
                throw new ArgumentNullException("keyBytes");

            byte[] outBytes = new byte[keyLen];
            for (int kb = 0; kb < keyLen; kb++)
                outBytes[kb] = (byte)0;

            byte[] keyHashBytes = keyBytes.TarBytes(hashBytes);

            if (keyHashBytes.Length >= keyLen)
                Array.Copy(keyHashBytes, 0, outBytes, 0, keyLen);
            else
                Array.Copy(keyHashBytes, 0, outBytes, 0, keyHashBytes.Length);

            return outBytes;
        }

        public static byte[] GetKeyBytesFromBytes(byte[] keyBytes, int keyLen)
        {
            int o = 0;
            if (keyBytes == null || keyBytes.Length == 0)
                throw new ArgumentNullException("keyBytes");

            byte[] outBytes = new byte[keyLen];
            for (o = 0; o < keyLen; o++)
                outBytes[o] = (byte)0;

            if (keyBytes.Length >= keyLen)
                Array.Copy(keyBytes, 0, outBytes, 0, keyLen);
            else
                Array.Copy(keyBytes, 0, outBytes, 0, keyBytes.Length);

            return outBytes;
        }


        #endregion GetUserKeyBytes

        /*
        public static ParamStruct GetKeyIvParams(ICipherParameters cipherParams) => GetKeyIvParams(cipherParams, 0, 0);
        
        public static ParamStruct GetKeyIvParams(ICipherParameters cipherParams, int keyLen, int ivLen)
        {
            byte[] keyBytes = new byte[0];
            byte[] ivBytes = new byte[0];
            ParamStruct paramS = new ParamStruct();
            
            if (cipherParams is KeyParameter)
            {
                keyBytes = ((KeyParameter)cipherParams).GetKey();
                keyBytes = keyBytes == null || keyBytes.Length == 0 ? new byte[0] : keyBytes;
                paramS = new ParamStruct(keyBytes);
            }
            if (cipherParams is ParametersWithIV)
            {
                if (((ParametersWithIV)cipherParams).Parameters is KeyParameter)
                {
                    keyBytes = ((KeyParameter)((ParametersWithIV)cipherParams).Parameters).GetKey();
                    keyBytes = keyBytes == null || keyBytes.Length == 0 ? new byte[0] : keyBytes;
                }

                ivBytes = ((ParametersWithIV)cipherParams).GetIV();
                ivBytes = ivBytes == null || ivBytes.Length == 0 ? new byte[0] : ivBytes;
                paramS = new ParamStruct(keyBytes, keyLen, ivBytes, ivLen);
            }
            
            if (keyBytes.Length == 0 && ivBytes.Length == 0)
                throw new ArgumentNullException("parameters", 
                    "KeyParameter and/or ParametersWithIV contain a null or empty key or iv.");


            return paramS;
        }
        */
    }



}

