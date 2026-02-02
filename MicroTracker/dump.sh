#!/bin/bash

OUTPUT_FILE="project_dump.txt"

# --- НАСТРОЙКИ ИГНОРИРОВАНИЯ ---
# Перечислите папки или файлы для игнорирования, разделяя их знаком "|"
# Пример: игнорируем bin, obj, git, папку Platforms, папку Fonts и файл MauiProgram.cs
EXCLUDE_PATTERN="bin/|obj/|.git/|.vs/|Platforms/|Resources/Fonts/|Resources/Images/"

echo "" > "$OUTPUT_FILE"
echo "Сбор файлов в $OUTPUT_FILE..."

# 1. Находим все .cs и .xaml файлы
# 2. Фильтруем через grep (исключаем паттерны)
find . -type f \( -name "*.cs" -o -name "*.xaml" \) | grep -vE "$EXCLUDE_PATTERN" | \
while read -r file; do
    # Убираем "./" в начале
    clean_name="${file#./}"
    
    echo "Обработка: $clean_name"
    
    echo "==============================================================================" >> "$OUTPUT_FILE"
    echo "// FILE: $clean_name" >> "$OUTPUT_FILE"
    echo "==============================================================================" >> "$OUTPUT_FILE"
    
    cat "$file" >> "$OUTPUT_FILE"
    echo -e "\n\n" >> "$OUTPUT_FILE"
done

echo "Готово! Файл создан: $OUTPUT_FILE"