#!/usr/bin/env bash
# Exécuté une fois à la création du conteneur, en root (Docker rootless sur le VPS).
set -euo pipefail
 
# Chemins des outils installés pour root, ajoutés à bash et zsh
TOOLS_PATH='export PATH="$HOME/.local/bin:$HOME/.dotnet/tools:$PATH"'
export PATH="$HOME/.local/bin:$HOME/.dotnet/tools:$PATH"
 
# Oh My Zsh pour root s'il n'est pas déjà là (l'image le met surtout pour l'utilisateur vscode)
if [ ! -d "$HOME/.oh-my-zsh" ]; then
  RUNZSH=no CHSH=no KEEP_ZSHRC=yes \
    sh -c "$(curl -fsSL https://raw.githubusercontent.com/ohmyzsh/ohmyzsh/master/tools/install.sh)" "" --unattended
fi
touch "$HOME/.zshrc" "$HOME/.bashrc"
for rc in "$HOME/.zshrc" "$HOME/.bashrc"; do
  grep -qF "$TOOLS_PATH" "$rc" || echo "$TOOLS_PATH" >> "$rc"
done
 
# uv + Spec Kit (CLI "specify"), depuis le dépôt officiel GitHub
if ! command -v uv >/dev/null; then curl -LsSf https://astral.sh/uv/install.sh | sh; fi
uv tool install --force specify-cli --from git+https://github.com/github/spec-kit.git
 
# .NET
dotnet --list-sdks
dotnet dev-certs https --trust 2>/dev/null || dotnet dev-certs https
dotnet tool update -g dotnet-ef
if ls *.sln *.slnx 2>/dev/null | grep -q .; then dotnet restore; fi
 
# Fichier de secrets local
[ -f .env ] || cp .env.example .env
 
echo "OK : dotnet $(dotnet --version), $(specify --version 2>/dev/null || echo 'specify installé'), claude $(claude --version 2>/dev/null || echo '?')"
 
