set dotenv-load

set shell := ["powershell.exe", "-c"]

all: build binds players

build:
	node ./classes.js > ./playerslot.txt

binds:
	cp ./defaultbind.txt E:/games/Homecoming/settings/live

players:
	cp ./playerslot.txt E:/games/Homecoming/accounts/{{env_var("ACCOUNT")}}
