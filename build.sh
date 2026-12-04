#!/bin/sh
# scripts/*.rb 를 하나로 합쳐 dist/MonsterSystem.rb 생성 (RMXP 스크립트 에디터에 한 칸으로 붙여넣기용)
cd "$(dirname "$0")"
mkdir -p dist
cat scripts/*.rb > dist/MonsterSystem.rb
echo "dist/MonsterSystem.rb 생성 ($(wc -l < dist/MonsterSystem.rb) 줄)"
