# Meterstand

This personal project is used with P1-Monitor software from ZTATZ (see https://ztatz.nl). 

Initially I used a simple HTML/Javascript page to get monthly energy consumption from my smart meter. But with an upgrade to a NAS with Docker container this wasn't doable anymore. So I rewrote it into C# with Blazor and a Docker-compose script.

## Requirements
- A NAS with Docker support eg [UGREEN DXP2800](https://nas-eu.ugreen.com/nl-nl/products/ugreen-nasync-dxp2800-nas-storage)
- P1-Monitor software from [ZTATZ](https://ztatz.nl) as [Docker Image](https://marcel.duketown.com/p1-monitor-docker-versie/)
- [P1 cable](https://www.sossolutions.nl/slimme-meter-kabel-p1-kabel-3-meter)

# Todo
- Replace hardcoded values with configuration options
- Clean up UI
- Generate .NET API client
- Pipeline (commit - PR - build - push to ACR - deploy to NAS)
- Replace AzureCR with [GitHub Container Registry](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry)

# Azure Container Registry
- docker tag meterstand jmthuis.azurecr.io/meterstand
- docker push jmthuis.azurecr.io/meterstand

- create ACR token credentials
- 
```
TOKEN_NAME=<token name>
TOKEN_PWD=<token password>

echo $TOKEN_PWD | docker login --username $TOKEN_NAME --password-stdin <hostname>.azurecr.io

sudo docker pull <hostname>.azurecr.io/meterstand

```