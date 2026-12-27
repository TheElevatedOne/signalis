# Radiowave: cheats for SIGNALIS, as a page of the Mods tab that Menu Module (../menu-module) adds to the game's
# settings. A MelonLoader 0.5 mod; building it builds Menu Module too.
#
#   make build       Build bin/<config>/Radiowave.dll
#   make install     Build and copy it into MELON_DIR/Mods (Menu Module has its own "make install")
#   make uninstall   Remove it from there
#   make package     Build the Thunderstore zip into dist/ (../tools/package.sh)
#   make icon        Draw icon.png again (tools/make_icon.py)
#   make clean
#
# Variables:
#   MELON_DIR   a SIGNALIS folder or mod manager profile with MelonLoader that has started the game once
#               (default: the test rig's copy if there is one, else GAME_DIR)
#   GAME_DIR    the SIGNALIS folder (default: the Steam install)
#   CONFIG      Release or Debug

STEAM    ?= $(HOME)/.local/share/Steam
GAME_DIR ?= $(STEAM)/steamapps/common/SIGNALIS
CONFIG   ?= Release
MELON_DIR ?= $(if $(wildcard ../.rig/game-melon/MelonLoader),$(abspath ../.rig/game-melon),$(GAME_DIR))

NAME    := $(shell bash -c 'source ./thunderstore.conf && echo $$NAME')
VERSION := $(shell bash -c 'source ./thunderstore.conf && echo $$VERSION')

DLL := bin/$(CONFIG)/$(NAME).dll

.PHONY: all build install uninstall package icon clean

all: build

build:
	@test -f "$(MELON_DIR)/MelonLoader/Managed/Assembly-CSharp.dll" || { echo "MELON_DIR=$(MELON_DIR) has no MelonLoader/Managed/Assembly-CSharp.dll: start the game once with MelonLoader"; exit 1; }
	dotnet build src/$(NAME)/$(NAME).csproj -c $(CONFIG) -p:MelonDir="$(MELON_DIR)"

install: build
	mkdir -p "$(MELON_DIR)/Mods"
	cp "$(DLL)" "$(MELON_DIR)/Mods/"
	@echo "Installed $(NAME) $(VERSION) to $(MELON_DIR)/Mods"

uninstall:
	rm -f "$(MELON_DIR)/Mods/$(NAME).dll"

package: build
	../tools/package.sh . "$(DLL)"

icon:
	python3 -I tools/make_icon.py icon.png

clean:
	rm -rf bin obj src/*/obj src/*/bin dist
