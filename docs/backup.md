# Backup do banco

Decisão: [ADR 0005](adr/0005-dados-postgres-neon.md). Workflow: [`backup.yml`](../.github/workflows/backup.yml), todo dia às 03:23 UTC.

1. `pg_dump` do Neon (formato *custom*), com o cliente na mesma versão principal do servidor.
2. A cópia é **restaurada num Postgres descartável** no próprio runner; se não voltar, o job fica vermelho.
3. Cifrada com [age](https://age-encryption.org): o GitHub só tem a chave **pública**.
4. Enviada ao bucket privado `galo-irlanda-backups` do R2, em `db/`. O R2 apaga depois de **30 dias**.

O repositório é público: os logs do workflow não mostram endereço, senha nem dados do banco, e a cópia nunca vira artefato do GitHub.

Só o banco entra. Fotos e documentos ficam no R2 (`galo-irlanda-fotos`) e **não** têm segunda cópia.

## Configuração (uma vez)

### 1. Chaves do age
Num computador seu (`brew install age` no Mac, `sudo apt install age` no WSL):

```bash
age-keygen -o galo-backup.key      # mostra a chave pública: age1...
```

Guarde o **conteúdo de `galo-backup.key` no gerenciador de senhas** e apague o arquivo. **Sem essa chave, nenhuma cópia pode ser aberta.** Ela não vai para o GitHub, para o Fly nem para o repositório.

### 2. Bucket no R2
1. R2 → **Create bucket** `galo-irlanda-backups` (localização: Europa). **Sem** domínio público.
2. Bucket → **Settings → Object lifecycle rules → Add rule**: apagar objetos **30 dias** depois de criados.
3. R2 → **Manage API tokens → Create API token**: *Object Read & Write*, **só neste bucket**. Anote Access Key ID, Secret Access Key e o endpoint S3 (`https://<account-id>.r2.cloudflarestorage.com`; com jurisdição UE, `...eu.r2.cloudflarestorage.com`).

### 3. Conexão do Neon
Neon → **Connect**: desligue *Connection pooling* e copie a *connection string* (`postgresql://...`). Não é a mesma forma do `ConnectionStrings__Db` da API (`Host=...`).

### 4. GitHub
Repositório → **Settings → Secrets and variables → Actions**:

| Onde | Nome | Valor |
|---|---|---|
| Secrets | `BACKUP_DATABASE_URL` | connection string direta do Neon |
| Secrets | `BACKUP_R2_ENDPOINT` | endpoint S3 do R2 |
| Secrets | `BACKUP_R2_ACCESS_KEY_ID` | do token do passo 2 |
| Secrets | `BACKUP_R2_SECRET_ACCESS_KEY` | do token do passo 2 |
| Variables | `BACKUP_AGE_RECIPIENT` | a chave pública `age1...` |

### 5. Primeira cópia
Com o workflow na `main`: GitHub → **Actions → Backup → Run workflow**. Termina verde e o arquivo aparece no bucket.

## Restaurar

Baixe a cópia pelo painel do R2 e abra com a chave guardada:

```bash
age --decrypt --identity galo-backup.key --output db.dump galo-AAAA-MM-DDTHHMMZ.dump.age
```

Restaure num banco **vazio** (um banco ou branch novo no Neon; nunca por cima do atual), com `pg_restore` da mesma versão principal:

```bash
pg_restore --dbname "postgresql://...banco-novo..." --no-owner --no-privileges --exit-on-error db.dump
```

Depois aponte a API para ele (`ConnectionStrings__Db` no `.env.production` → `fly secrets set`). As chaves do Data Protection vão junto, então sessões e QR das carteirinhas continuam valendo. Dados apagados depois da cópia (contas excluídas, por exemplo) voltam: refaça essas exclusões.

Apague `db.dump` e `galo-backup.key` do computador ao terminar.

## Teste trimestral
O workflow prova que a cópia restaura, mas não que **você** consegue abri-la. A cada três meses: baixe a mais recente, decifre com a chave do gerenciador de senhas e restaure num Postgres local:

```bash
docker run -d --name galo-restore -e POSTGRES_PASSWORD=teste postgres:17-alpine   # use a versão que o workflow mostrar
sleep 10
docker exec -i galo-restore pg_restore -h 127.0.0.1 -U postgres -d postgres --no-owner --no-privileges --exit-on-error < db.dump
docker exec galo-restore psql -h 127.0.0.1 -U postgres -c "select count(*) from members"
docker rm -f galo-restore && rm db.dump
```

## Quando o job fica vermelho
O GitHub avisa por e-mail quem mexeu por último no agendamento. Ele também **desliga agendamentos** de repositório público sem atividade por 60 dias: confira em Actions se o projeto ficar parado.
