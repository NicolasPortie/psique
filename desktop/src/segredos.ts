import { safeStorage } from 'electron';
import { randomBytes } from 'node:crypto';
import { existsSync, mkdirSync, readdirSync, readFileSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

export interface Segredos {
  jwt: string;
  hash: string;
}

export function carregarSegredos(pasta: string): Segredos {
  if (!safeStorage.isEncryptionAvailable()) {
    throw new Error('O Windows não disponibilizou a proteção dos segredos. Entre na sua conta do Windows e tente novamente.');
  }

  const arquivo = join(pasta, 'segredos.dpapi');
  mkdirSync(pasta, { recursive: true });
  let conteudo: Buffer;
  try {
    conteudo = readFileSync(arquivo);
  } catch (erro) {
    if ((erro as NodeJS.ErrnoException).code !== 'ENOENT') throw erro;
    const pastaChaves = join(pasta, 'chaves-protecao');
    if (existsSync(pastaChaves) && readdirSync(pastaChaves).length) throw new Error('Restaure o arquivo de segredos do consultório antes de abrir a Psique.');
    const segredos = { jwt: randomBytes(32).toString('hex'), hash: randomBytes(32).toString('base64') };
    const temporario = join(pasta, `segredos-${randomBytes(8).toString('hex')}.tmp`);
    try {
      writeFileSync(temporario, safeStorage.encryptString(JSON.stringify(segredos)), { flag: 'wx', flush: true });
      renameSync(temporario, arquivo);
    } finally {
      rmSync(temporario, { force: true });
    }
    return segredos;
  }

  try {
    const dados: unknown = JSON.parse(safeStorage.decryptString(conteudo));
    if (!dados || typeof dados !== 'object' ||
      !('jwt' in dados) || typeof dados.jwt !== 'string' || !/^[a-f0-9]{64}$/.test(dados.jwt) ||
      !('hash' in dados) || typeof dados.hash !== 'string' || !/^[A-Za-z0-9+/]{43}=$/.test(dados.hash)) {
      throw new Error('Formato inválido.');
    }
    return { jwt: dados.jwt, hash: dados.hash };
  } catch {
    throw new Error('Os segredos do consultório não puderam ser lidos. Entre na mesma conta do Windows que configurou a Psique.');
  }
}
