PROJECT_NAME := kabooom
DATE := $(shell date +%Y%m%d-%H%M)
CODE_ARCHIVE := $(PROJECT_NAME)-code-$(DATE).zip
FULL_ARCHIVE := $(PROJECT_NAME)-full-$(DATE).zip

WEB_DIR ?= Builds/Web
WEB_PORT ?= 8080

.PHONY: help archive full-archive web clean

help:
	@echo "Targets:"
	@echo "  make archive       - Archive scripts, UI, configs, README and Makefile"
	@echo "  make full-archive  - Archive project without Library/Temp/Logs/Build/.git"
	@echo "  make web           - Serve WebGL build ($(WEB_DIR)) on http://localhost:$(WEB_PORT)"
	@echo "  make clean         - Remove generated *.zip archives"

archive:
	zip -r "$(CODE_ARCHIVE)" \
		Assets/_Project/Scripts \
		Assets/_Project/UI \
		Assets/_Project/Configs \
		README.md \
		Makefile \
		-x "*.DS_Store"
	@echo "Created $(CODE_ARCHIVE)"

full-archive:
	zip -r "$(FULL_ARCHIVE)" . \
		-x ".git/*" \
		-x "Library/*" \
		-x "Temp/*" \
		-x "Obj/*" \
		-x "Logs/*" \
		-x "Build/*" \
		-x "Builds/*" \
		-x "UserSettings/*" \
		-x "*.csproj" \
		-x "*.sln" \
		-x "*.DS_Store" \
		-x "*.zip"
	@echo "Created $(FULL_ARCHIVE)"

web:
	@test -f "$(WEB_DIR)/index.html" || (echo "WebGL build not found at $(WEB_DIR)/index.html. Build WebGL into $(WEB_DIR) first." && exit 1)
	@echo "Serving $(WEB_DIR) at http://localhost:$(WEB_PORT) (Ctrl+C to stop)"
	@(sleep 1 && open "http://localhost:$(WEB_PORT)") &
	@python3 -m http.server $(WEB_PORT) --directory "$(WEB_DIR)"

clean:
	rm -f $(PROJECT_NAME)-*.zip
