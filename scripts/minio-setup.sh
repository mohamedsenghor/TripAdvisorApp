#!/usr/bin/env bash
set -euo pipefail

# Script to create a MinIO bucket and upload a placeholder image for local development.
# It will install `mc` (MinIO client) locally if not found.

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"

MINIO_ENDPOINT="http://127.0.0.1:9000"
MINIO_USER="minioadmin"
MINIO_PASS="minioadmin"
BUCKET_NAME="tripadvisorapp"
PLACEHOLDER_URL="https://placehold.co/600x400/000000/FFFFFF?text=Apartment+Image+1"
PLACEHOLDER_FILE="${ROOT_DIR}/.tmp/placeholder.jpg"
MC_BIN=""

mkdir -p "${ROOT_DIR}/.tmp"

echo "[minio-setup] Checking for 'mc' (MinIO Client)..."
if command -v mc >/dev/null 2>&1; then
  MC_BIN="$(command -v mc)"
  echo "[minio-setup] found mc at ${MC_BIN}"
else
  # Try to download mc into .local/bin inside repo (doesn't require sudo)
  TARGET_DIR="${ROOT_DIR}/.local/bin"
  mkdir -p "${TARGET_DIR}"
  case "$(uname -s)-$(uname -m)" in
    Darwin-arm64)
      MC_URL="https://dl.min.io/client/mc/release/darwin-arm64/mc" ;;
    Darwin-x86_64)
      MC_URL="https://dl.min.io/client/mc/release/darwin-amd64/mc" ;;
    Linux-x86_64)
      MC_URL="https://dl.min.io/client/mc/release/linux-amd64/mc" ;;
    Linux-arm64)
      MC_URL="https://dl.min.io/client/mc/release/linux-arm64/mc" ;;
    *)
      echo "[minio-setup] Unsupported platform: $(uname -s) $(uname -m). Please install 'mc' manually." >&2
      exit 1
      ;;
  esac

  echo "[minio-setup] Downloading mc from ${MC_URL} ..."
  curl -sSL "${MC_URL}" -o "${TARGET_DIR}/mc"
  chmod +x "${TARGET_DIR}/mc"
  MC_BIN="${TARGET_DIR}/mc"
  echo "[minio-setup] mc installed at ${MC_BIN}"
fi

echo "[minio-setup] Setting mc alias to MinIO server ${MINIO_ENDPOINT} ..."
"${MC_BIN}" alias set local "${MINIO_ENDPOINT}" "${MINIO_USER}" "${MINIO_PASS}"

echo "[minio-setup] Creating bucket '${BUCKET_NAME}' if not exists..."
"${MC_BIN}" mb --ignore-existing local/${BUCKET_NAME}

echo "[minio-setup] Applying a permissive CORS policy to the bucket (for local dev)..."
cat > "${ROOT_DIR}/.tmp/minio-cors.json" <<'JSON'
[
  {
    "AllowedOrigins": ["http://localhost:3000"],
    "AllowedMethods": ["GET","PUT","POST","DELETE"],
    "AllowedHeaders": ["*"],
    "ExposeHeaders": ["ETag"],
    "MaxAgeSeconds": 3000
  }
]
JSON

# `mc admin bucket cors set` requires admin privileges available via alias credentials
"${MC_BIN}" admin bucket cors set local/${BUCKET_NAME} ${ROOT_DIR}/.tmp/minio-cors.json || echo "[minio-setup] cors set may not be supported on this mc version"

echo "[minio-setup] Downloading placeholder image to ${PLACEHOLDER_FILE} ..."
curl -sSL "${PLACEHOLDER_URL}" -o "${PLACEHOLDER_FILE}"

OBJECT_NAME="placeholders/placeholder-600x400.jpg"
echo "[minio-setup] Uploading placeholder image to bucket local/${BUCKET_NAME} as ${OBJECT_NAME} ..."
"${MC_BIN}" cp "${PLACEHOLDER_FILE}" local/${BUCKET_NAME}/${OBJECT_NAME}

echo "[minio-setup] Uploaded. Object path: ${BUCKET_NAME}/${OBJECT_NAME}"

echo "[minio-setup] Example presigned GET URL (valid 1 hour):"
"${MC_BIN}" share download local/${BUCKET_NAME}/${OBJECT_NAME} || echo "(share generation may not be supported on this mc version)"

echo "[minio-setup] Done."
echo "You can view MinIO Console at: http://127.0.0.1:9001 (user: ${MINIO_USER}, pass: ${MINIO_PASS})"
