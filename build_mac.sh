#!/bin/bash
set -e

APP_NAME="Heapsort"
EXE_NAME="heapsort"          # имя сборки из csproj (AssemblyName)
PUBLISH_DIR="publish/mac"
BUNDLE="$APP_NAME.app"

# 1. Публикация под Apple Silicon (M1/M2/M3)
dotnet publish -c Release -r osx-arm64 --self-contained true -o "$PUBLISH_DIR"

# 2. Структура бандла
rm -rf "$BUNDLE"
mkdir -p "$BUNDLE/Contents/MacOS"
mkdir -p "$BUNDLE/Contents/Resources"

# 3. Копируем всё опубликованное внутрь .app
cp -R "$PUBLISH_DIR/." "$BUNDLE/Contents/MacOS/"

# 4. Info.plist
cat > "$BUNDLE/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>$APP_NAME</string>
    <key>CFBundleDisplayName</key>
    <string>Пирамидальная сортировка</string>
    <key>CFBundleIdentifier</key>
    <string>ru.coursework.heapsort</string>
    <key>CFBundleVersion</key>
    <string>1.0.0</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0.0</string>
    <key>CFBundleExecutable</key>
    <string>$EXE_NAME</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>LSMinimumSystemVersion</key>
    <string>11.0</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
EOF

# 5. Право на запуск
chmod +x "$BUNDLE/Contents/MacOS/$EXE_NAME"

echo "Готово: $BUNDLE — можно открывать двойным кликом"