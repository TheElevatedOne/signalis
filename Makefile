# Radiowave: a cheat menu for SIGNALIS, in two separate versions built from the same cheats (src/Common):
#   src/BepInEx       BepInEx 6 (IL2CPP) plugin  -> bin/BepInEx/<config>/Radiowave.dll
#   src/MelonLoader   MelonLoader 0.5 mod        -> bin/MelonLoader/<config>/Radiowave.dll
#
#   make build                  Build both versions
#   make build-bepinex          Build the BepInEx plugin
#   make build-melonloader      Build the MelonLoader mod
#   make install                Build the BepInEx plugin and copy it into the game (BepInEx/plugins/ELEVATED-Radiowave)
#   make uninstall              Remove it from the game
#   make install-melonloader    Build the MelonLoader mod and copy it into MELON_DIR/Mods
#   make uninstall-melonloader  Remove it from there
#   make package                Build both Thunderstore zips into dist/ (see package.sh)
#   make package-bepinex, make package-melonloader
#   make icon                   Draw icon.png again (tools/make_icon.py)
#   make bepinex                Put BepInEx 6 (IL2CPP) into the game: copied from BEPINEX_SRC, and Wine is told to load
#                               its winhttp.dll (tools/winhttp-override.sh)
#   make unbepinex              Take BepInEx and the plugin out of the game again
#   make clean
#
# Variables:
#   GAME_DIR     the SIGNALIS folder (default: the Steam install)
#   MELON_DIR    a SIGNALIS folder or mod manager profile with MelonLoader that has started the game once
#                (default: the test rig's copy if there is one, else GAME_DIR)
#   BEPINEX_SRC  a game folder that already has BepInEx 6 IL2CPP (default: the test rig's copy)
#   PREFIX       the game's Wine prefix
#   CONFIG       Release or Debug

STEAM    ?= $(HOME)/.local/share/Steam
GAME_DIR ?= $(STEAM)/steamapps/common/SIGNALIS
CONFIG   ?= Release
BEPINEX_SRC ?= .rig/game
MELON_DIR ?= $(if $(wildcard .rig/game-melon/MelonLoader),$(CURDIR)/.rig/game-melon,$(GAME_DIR))
PREFIX ?= $(STEAM)/steamapps/compatdata/1262350/pfx

NAMESPACE := $(shell bash -c 'source ./thunderstore.conf && echo $$NAMESPACE')
NAME      := $(shell bash -c 'source ./thunderstore.conf && echo $$NAME')
VERSION   := $(shell bash -c 'source ./thunderstore.conf && echo $$VERSION')

BEPINEX_DLL := bin/BepInEx/$(CONFIG)/$(NAME).dll
MELON_DLL   := bin/MelonLoader/$(CONFIG)/$(NAME).dll
PLUGIN_DIR  := $(GAME_DIR)/BepInEx/plugins/$(NAMESPACE)-$(NAME)

.PHONY: all build build-bepinex build-melonloader install uninstall install-melonloader uninstall-melonloader \
        package package-bepinex package-melonloader icon bepinex unbepinex clean

all: build

build: build-bepinex build-melonloader

build-bepinex:
	dotnet build src/BepInEx/$(NAME).csproj -c $(CONFIG) -p:Version=$(VERSION) -p:GameDir="$(GAME_DIR)"

build-melonloader:
	@test -f "$(MELON_DIR)/MelonLoader/Managed/Assembly-CSharp.dll" || { echo "MELON_DIR=$(MELON_DIR) has no MelonLoader/Managed/Assembly-CSharp.dll: start the game once with MelonLoader"; exit 1; }
	dotnet build src/MelonLoader/$(NAME).csproj -c $(CONFIG) -p:Version=$(VERSION) -p:MelonDir="$(MELON_DIR)"

install: build-bepinex
	mkdir -p "$(PLUGIN_DIR)"
	cp "$(BEPINEX_DLL)" "$(PLUGIN_DIR)/"
	@echo "Installed $(NAME) $(VERSION) (BepInEx) to $(PLUGIN_DIR)"

uninstall:
	rm -rf "$(PLUGIN_DIR)"

install-melonloader: build-melonloader
	mkdir -p "$(MELON_DIR)/Mods"
	cp "$(MELON_DLL)" "$(MELON_DIR)/Mods/"
	@echo "Installed $(NAME) $(VERSION) (MelonLoader) to $(MELON_DIR)/Mods"

uninstall-melonloader:
	rm -f "$(MELON_DIR)/Mods/$(NAME).dll"

package: package-bepinex package-melonloader

package-bepinex: build-bepinex
	./package.sh bepinex "$(BEPINEX_DLL)"

package-melonloader: build-melonloader
	./package.sh melonloader "$(MELON_DLL)"

icon:
	python3 -I tools/make_icon.py icon.png

bepinex:
	@test -f "$(BEPINEX_SRC)/BepInEx/core/BepInEx.Unity.IL2CPP.dll" || { echo "no BepInEx in $(BEPINEX_SRC)"; exit 1; }
	mkdir -p "$(GAME_DIR)/BepInEx"
	cp -a "$(BEPINEX_SRC)/BepInEx/core" "$(GAME_DIR)/BepInEx/"
	@for d in interop unity-libs; do [ ! -d "$(BEPINEX_SRC)/BepInEx/$$d" ] || cp -a "$(BEPINEX_SRC)/BepInEx/$$d" "$(GAME_DIR)/BepInEx/"; done
	cp -a "$(BEPINEX_SRC)/dotnet" "$(BEPINEX_SRC)/winhttp.dll" "$(BEPINEX_SRC)/doorstop_config.ini" "$(BEPINEX_SRC)/.doorstop_version" "$(GAME_DIR)/"
	@# No console window next to the game (BepInEx fills in the rest of its config on the first start).
	@mkdir -p "$(GAME_DIR)/BepInEx/config"
	@[ -f "$(GAME_DIR)/BepInEx/config/BepInEx.cfg" ] || printf '[Logging.Console]\n\nEnabled = false\n' > "$(GAME_DIR)/BepInEx/config/BepInEx.cfg"
	tools/winhttp-override.sh "$(PREFIX)" on
	@echo "BepInEx is in $(GAME_DIR)"

unbepinex:
	rm -rf "$(GAME_DIR)/BepInEx" "$(GAME_DIR)/dotnet" "$(GAME_DIR)/winhttp.dll" "$(GAME_DIR)/doorstop_config.ini" "$(GAME_DIR)/.doorstop_version"
	tools/winhttp-override.sh "$(PREFIX)" off

clean:
	rm -rf bin obj src/*/obj src/*/bin tools/rigmod/obj tools/rigmod/bin tools/rigmod/*/obj tools/rigmod/*/bin dist
