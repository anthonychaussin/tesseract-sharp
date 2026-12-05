#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
OUT_DIR="${1:-$ROOT_DIR/native/artifacts/linux-x64}"
# Workflow may pass a relative path; resolve before any cd.
mkdir -p "$OUT_DIR"
OUT_DIR="$(cd "$OUT_DIR" && pwd)"
RID="$(basename "$OUT_DIR")"
TESSERACT_REF="${TESSERACT_REF:-5.5.5}"
LEPTONICA_VERSION="${LEPTONICA_VERSION:-1.87.0}"

BUILD_ROOT="$ROOT_DIR/native/_build/$RID"
SRC_DIR="$BUILD_ROOT/src"
INSTALL_DIR="$BUILD_ROOT/install"

mkdir -p "$SRC_DIR" "$INSTALL_DIR"

cd "$SRC_DIR"

LEPT_ARCHIVE="leptonica-${LEPTONICA_VERSION}.tar.gz"
TESSERACT_REPO="${TESSERACT_REPO:-https://github.com/tesseract-ocr/tesseract}"
TESS_ARCHIVE="tesseract-${TESSERACT_REF}.tar.gz"

resolve_tesseract_ref() {
  local repo="$1"
  local ref="$2"

  if git ls-remote --exit-code --heads --tags "$repo" "$ref" >/dev/null 2>&1; then
    echo "$ref"
    return
  fi

  if git ls-remote --exit-code --heads --tags "$repo" "v${ref}" >/dev/null 2>&1; then
    echo "v${ref}"
    return
  fi

  echo "main"
}

if [ ! -f "$LEPT_ARCHIVE" ]; then
  LEPT_URL_PRIMARY="https://github.com/DanBloomberg/leptonica/releases/download/${LEPTONICA_VERSION}/leptonica-${LEPTONICA_VERSION}.tar.gz"
  LEPT_URL_FALLBACK="https://www.leptonica.org/source/leptonica-${LEPTONICA_VERSION}.tar.gz"

  if ! curl -fL --retry 5 --retry-all-errors -o "$LEPT_ARCHIVE" "$LEPT_URL_PRIMARY"; then
    curl -fL --retry 5 --retry-all-errors -o "$LEPT_ARCHIVE" "$LEPT_URL_FALLBACK"
  fi
fi
rm -rf "leptonica-${LEPTONICA_VERSION}" "tesseract"

tar -xf "$LEPT_ARCHIVE"

RESOLVED_TESSERACT_REF="$(resolve_tesseract_ref "$TESSERACT_REPO" "$TESSERACT_REF")"
echo "Using Tesseract ref: ${RESOLVED_TESSERACT_REF} (requested: ${TESSERACT_REF})"

if [ ! -d "tesseract" ]; then
  git clone --depth 1 --branch "$RESOLVED_TESSERACT_REF" "$TESSERACT_REPO" tesseract
else
  git -C tesseract remote set-url origin "$TESSERACT_REPO"
  git -C tesseract fetch --depth 1 origin "$RESOLVED_TESSERACT_REF"
  git -C tesseract checkout -f "$RESOLVED_TESSERACT_REF"
fi

cmake -S "leptonica-${LEPTONICA_VERSION}" -B "$BUILD_ROOT/leptonica" \
  -DCMAKE_BUILD_TYPE=Release \
  -DCMAKE_INSTALL_PREFIX="$INSTALL_DIR" \
  -DBUILD_SHARED_LIBS=ON

cmake --build "$BUILD_ROOT/leptonica" --config Release --target install -j"$(nproc)"

cmake -S "tesseract" -B "$BUILD_ROOT/tesseract" \
  -DCMAKE_BUILD_TYPE=Release \
  -DCMAKE_INSTALL_PREFIX="$INSTALL_DIR" \
  -DCMAKE_PREFIX_PATH="$INSTALL_DIR" \
  -DBUILD_TRAINING_TOOLS=OFF \
  -DBUILD_TRAINING=OFF \
  -DSW_BUILD=OFF \
  -DGRAPHICS_DISABLED=ON \
  -DBUILD_TESTS=OFF \
  -DBUILD_SHARED_LIBS=ON

cmake --build "$BUILD_ROOT/tesseract" --config Release --target install -j"$(nproc)"

cp -f "$INSTALL_DIR/lib/libtesseract.so"* "$OUT_DIR/"
cp -f "$INSTALL_DIR/lib/liblept"*.so* "$OUT_DIR/" || true
cp -f "$INSTALL_DIR/lib/libleptonica"*.so* "$OUT_DIR/" || true




