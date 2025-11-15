import { AuthInfo, AuthResult, User, UserKey } from '@melodiy/types';
import { AXIOS, setAccessToken } from '../axios';
import srp from 'secure-remote-password/client';
//@ts-ignore
import { pbkdf2 } from 'browser-crypto';
import * as openpgp from 'openpgp';

// ============================================================================
// Constants & Configuration
// ============================================================================

const PASSWORD_HASH_SETTINGS = {
  iterations: 500000,
  hashAlgorithm: 'sha512',
  keyLength: 32,
} as const;

const KEY_DERIVATION_PURPOSES = {
  SRP: 'srp-authentication',
  AES: 'aes-key-encryption',
  PGP: 'pgp-key-protection',
} as const;

// ============================================================================
// Type Definitions
// ============================================================================

interface EncryptedKeyDetails {
  encryptedKey: string;
  iv: string;
}

// ============================================================================
// Public API Functions
// ============================================================================

/**
 * Registers a new user with SRP authentication and generates encryption keys
 * @param username - The username to register
 * @param password - The user's password (never sent to server)
 * @param setup - Whether this is initial setup
 * @returns The newly created user
 */
export async function registerUser(
  username: string,
  password: string,
  setup: boolean
): Promise<User> {
  // Generate SRP salt
  const salt = srp.generateSalt();

  // Derive the master key from password using PBKDF2
  const masterKey = await deriveKey(password, salt, KEY_DERIVATION_PURPOSES.SRP);

  // Create SRP verifier (server will store this, not the password)
  const srpPrivateKey = srp.derivePrivateKey(
    salt,
    username.toLowerCase(),
    masterKey
  );
  const verifier = srp.deriveVerifier(srpPrivateKey);

  // Register user with server
  const user = await callRegistration(username, salt, verifier, setup);

  // Generate PGP key pair for end-to-end encryption
  const { privateKey, publicKey } = await generatePGPKeyPair(
    username,
    masterKey
  );

  // Derive AES key for encrypting the PGP private key
  const aesKey = await deriveKey(password, salt, KEY_DERIVATION_PURPOSES.AES);

  // Encrypt the PGP private key with AES-GCM
  const encryptedPrivateKeyDetails = await encryptPrivateKey(
    privateKey,
    aesKey
  );

  if (!encryptedPrivateKeyDetails.encryptedKey) {
    throw new Error(
      'Unable to create encryption key, please contact an administrator'
    );
  }

  // Store encrypted keys on server
  const keyCreated = await callCreateKey(
    publicKey,
    encryptedPrivateKeyDetails.encryptedKey,
    encryptedPrivateKeyDetails.iv
  );

  if (!keyCreated) {
    throw new Error(
      'Unable to create encryption key, please contact an administrator'
    );
  }

  return user;
}

/**
 * Authenticates a user using SRP protocol
 * @param username - The username to authenticate
 * @param password - The user's password (never sent to server)
 * @returns The authenticated user and their decrypted keys
 */
export async function login(
  username: string,
  password: string
): Promise<{ user: User; keys: UserKey[] }> {
  // Step 1: Request authentication info from server
  const { data: authInfo } = await AXIOS.post<AuthInfo>('/auth/info', {
    username,
  });

  // Step 2: Generate client ephemeral key pair
  const clientEphemeral = srp.generateEphemeral();

  // Step 3: Derive keys from password
  const masterKey = await deriveKey(
    password,
    authInfo.salt,
    KEY_DERIVATION_PURPOSES.SRP
  );

  // Step 4: Derive SRP private key
  const privateKey = srp.derivePrivateKey(
    authInfo.salt,
    username.toLowerCase(),
    masterKey
  );

  // Step 5: Derive client session and proof
  const clientSession = srp.deriveSession(
    clientEphemeral.secret,
    authInfo.serverEphemeral,
    authInfo.salt,
    username.toLowerCase(),
    privateKey
  );

  // Step 6: Send proof to server and get authentication result
  const { data: authResponse } = await AXIOS.post<AuthResult>('/auth/', {
    username,
    clientEphemeral: clientEphemeral.public,
    clientProof: clientSession.proof,
    srpSession: authInfo.srpSession,
  });

  // Step 7: CRITICAL - Verify server's proof (mutual authentication)
  try {
    srp.verifySession(
      clientEphemeral.public,
      clientSession,
      authResponse.serverProof
    );
  } catch (error) {
    throw new Error(
      'Server authentication failed - potential man-in-the-middle attack detected'
    );
  }

  // Step 8: Set access token
  setAccessToken(authResponse.accessToken);

  // Step 9: Retrieve and decrypt user's encryption keys
  const aesKey = await deriveKey(
    password,
    authInfo.salt,
    KEY_DERIVATION_PURPOSES.AES
  );
  const keys = await getKeys(masterKey, aesKey);

  return { user: authResponse.user, keys };
}

/**
 * Retrieves and decrypts user's encryption keys
 * @param pgpPassphrase - Passphrase for PGP private key
 * @param aesKey - AES key for decrypting the stored private key
 * @returns Array of decrypted user keys
 */
export async function getKeys(
  pgpPassphrase: string,
  aesKey: string
): Promise<UserKey[]> {
  const { data: keys } = await AXIOS.get<UserKey[]>('/auth/keys');

  if (!keys || keys.length === 0) {
    return [];
  }

  const decryptedKeys: UserKey[] = [];

  for (const key of keys) {
    try {
      // Decrypt the AES-encrypted PGP private key
      const privateKeyArmored = await decryptPrivateKey(
        key.privateKey,
        key.salt,
        aesKey
      );

      if (!privateKeyArmored) {
        console.error('Failed to decrypt private key');
        continue;
      }

      // Decrypt the PGP private key with the passphrase
      const privateKey = await openpgp.decryptKey({
        privateKey: await openpgp.readPrivateKey({
          armoredKey: privateKeyArmored,
        }),
        passphrase: pgpPassphrase,
      });

      decryptedKeys.push({
        ...key,
        privateKey: '', // Clear encrypted data
        salt: '', // Clear salt
        privateKeyDecoded: privateKey,
      });
    } catch (error) {
      console.error('Error decrypting key:', error);
      // Continue with other keys instead of failing completely
    }
  }

  return decryptedKeys;
}

// ============================================================================
// Private Helper Functions
// ============================================================================

/**
 * Calls the registration endpoint
 */
async function callRegistration(
  username: string,
  salt: string,
  verifier: string,
  setup: boolean
): Promise<User> {
  const endpoint = setup ? '/setup/register' : '/auth/register';
  const { data } = await AXIOS.post<AuthResult>(endpoint, {
    username,
    salt,
    verifier,
  });

  setAccessToken(data.accessToken);
  return data.user;
}

/**
 * Calls the create key endpoint
 */
async function callCreateKey(
  publicKey: string,
  privateKey: string,
  iv: string
): Promise<boolean> {
  try {
    const { status } = await AXIOS.post('/auth/key/', {
      publicKey,
      privateKey,
      salt: iv,
    });

    return status === 200;
  } catch (error) {
    console.error('Error creating key:', error);
    return false;
  }
}

/**
 * Generates a PGP key pair for end-to-end encryption
 */
async function generatePGPKeyPair(
  username: string,
  passphrase: string
): Promise<{ privateKey: string; publicKey: string }> {
  return await openpgp.generateKey({
    type: 'rsa',
    rsaBits: 4096,
    userIDs: [{ name: username }],
    passphrase: passphrase,
  });
}

/**
 * Derives a key using PBKDF2 with a specific purpose
 * This prevents key reuse across different contexts
 */
async function deriveKey(
  password: string,
  salt: string,
  purpose: string
): Promise<string> {
  // Append purpose to salt to create domain separation
  const purposeSalt = `${salt}:${purpose}`;

  return new Promise((resolve, reject) => {
    pbkdf2(
      password,
      purposeSalt,
      PASSWORD_HASH_SETTINGS.iterations,
      PASSWORD_HASH_SETTINGS.keyLength,
      PASSWORD_HASH_SETTINGS.hashAlgorithm,
      (error: unknown, derivedKey: ArrayBuffer) => {
        if (error) {
          reject(new Error('Key derivation failed'));
        } else {
          resolve(encodeArrayBufferToBase64(derivedKey));
        }
      }
    );
  });
}

/**
 * Encrypts a private key using AES-GCM
 * AES-GCM provides both confidentiality and authenticity
 */
async function encryptPrivateKey(
  privateKey: string,
  aesKey: string
): Promise<EncryptedKeyDetails> {
  try {
    const textEncoder = new TextEncoder();

    // Generate a random IV (initialization vector) for AES-GCM
    const iv = crypto.getRandomValues(new Uint8Array(16));

    // Import the AES key
    const cryptoKey = await crypto.subtle.importKey(
      'raw',
      decodeBase64ToArrayBuffer(aesKey),
      { name: 'AES-GCM' },
      false,
      ['encrypt', 'decrypt']
    );

    // Encrypt the private key
    const encryptedData = await crypto.subtle.encrypt(
      { name: 'AES-GCM', iv },
      cryptoKey,
      textEncoder.encode(privateKey)
    );

    return {
      encryptedKey: encodeArrayBufferToBase64(encryptedData),
      iv: encodeArrayBufferToBase64(iv),
    };
  } catch (error) {
    console.error('Encryption error:', error);
    throw new Error('Failed to encrypt private key');
  }
}

/**
 * Decrypts a private key using AES-GCM
 */
async function decryptPrivateKey(
  encryptedPrivateKey: string,
  iv: string,
  aesKey: string
): Promise<string> {
  try {
    const textDecoder = new TextDecoder();

    // Import the AES key
    const cryptoKey = await crypto.subtle.importKey(
      'raw',
      decodeBase64ToArrayBuffer(aesKey),
      { name: 'AES-GCM' },
      false,
      ['encrypt', 'decrypt']
    );

    // Decrypt the private key
    const decryptedData = await crypto.subtle.decrypt(
      { name: 'AES-GCM', iv: decodeBase64ToArrayBuffer(iv) },
      cryptoKey,
      decodeBase64ToArrayBuffer(encryptedPrivateKey)
    );

    return textDecoder.decode(decryptedData);
  } catch (error) {
    console.error('Decryption error:', error);
    throw new Error('Failed to decrypt private key - incorrect password or corrupted data');
  }
}

// ============================================================================
// Encoding Utilities
// ============================================================================

/**
 * Encodes an ArrayBuffer to a base64 string
 */
function encodeArrayBufferToBase64(buffer: ArrayBuffer): string {
  return btoa(
    Array.from(new Uint8Array(buffer))
      .map((byte) => String.fromCharCode(byte))
      .join('')
  );
}

/**
 * Decodes a base64 string to a Uint8Array
 */
function decodeBase64ToArrayBuffer(base64: string): Uint8Array {
  return Uint8Array.from(atob(base64), (char) => char.charCodeAt(0));
}
