#!/bin/bash
# Сборка Windows-версии (self-contained, один .exe + папки data/ и Examples/)
# Запускать на Windows: через Git Bash, WSL или PowerShell (bash build_win.sh).
# Либо просто выполните команды из блока "dotnet publish" ниже вручную.
set -e

PUBLISH_DIR="publish/win"
OUT_ZIP="Heapsort-win-x64.zip"

# 1. Публикация под Windows x64 (self-contained — .exe работает без установленного .NET)
dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=false `
    -o "$PUBLISH_DIR"

# 2. Рядом с exe кладём папки с данными и примерами
#    (SavePaths.cs для опубликованной версии использует каталог рядом с exe)
mkdir -p "$PUBLISH_DIR/data" "$PUBLISH_DIR/Examples"
cp -f data/*.json      "$PUBLISH_DIR/data/"     2>/dev/null || true
cp -f Examples/*       "$PUBLISH_DIR/Examples/" 2>/dev/null || true

# 3. Архив для переноса на другой компьютер
if command -v zip >/dev/null 2>&1; then
    rm -f "$OUT_ZIP"
    (cd "$PUBLISH_DIR" && zip -qr "../$OUT_ZIP" .)
    echo "Готово: $OUT_ZIP"
else
    echo "zip не найден — файлы лежат в $PUBLISH_DIR/heapsort.exe"
fi

echo "Запуск: $PUBLISH_DIR/heapsort.exe"
