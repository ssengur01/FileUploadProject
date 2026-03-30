$ErrorActionPreference = "Stop"

function BuildAndDeploy($imageName, $dockerfile, $deploymentName) {
    Write-Host "Building $imageName..."
    docker build -t $imageName -f $dockerfile .
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $imageName" }

    Write-Host "Saving $imageName..."
    docker save $imageName -o "docker/$($imageName -replace ':', '_').tar"
    if ($LASTEXITCODE -ne 0) { throw "Save failed for $imageName" }

    Write-Host "Importing $imageName to k3s..."
    wsl -d Ubuntu -u root sh -c "k3s ctr images import /mnt/c/BackendMimariTasarim/docker/$($imageName -replace ':', '_').tar"
    if ($LASTEXITCODE -ne 0) { throw "Import failed for $imageName" }

    Remove-Item "docker/$($imageName -replace ':', '_').tar" -Force

    Write-Host "Rolling out $deploymentName..."
    kubectl --kubeconfig k8s\linux-kubeconfig.yaml --insecure-skip-tls-verify=true rollout restart deployment/$deploymentName -n hr-system
    if ($LASTEXITCODE -ne 0) { throw "Rollout failed for $deploymentName" }

    Write-Host "Cooling down for 5 seconds..."
    Start-Sleep -Seconds 5
}

BuildAndDeploy "hr-identity-api:latest" "src/Services/Identity/HR.Identity.API/Dockerfile" "identity-api"
BuildAndDeploy "hr-user-api:latest" "src/Services/User/HR.User.API/Dockerfile" "user-api"
BuildAndDeploy "hr-fileupload-api:latest" "src/Services/FileUpload/HR.FileUpload.API/Dockerfile" "fileupload-api"
BuildAndDeploy "hr-metadata-api:latest" "src/Services/Metadata/HR.Metadata.API/Dockerfile" "metadata-api"
BuildAndDeploy "hr-notification-api:latest" "src/Services/Notification/HR.Notification.API/Dockerfile" "notification-api"
BuildAndDeploy "hr-blockchain-api:latest" "src/Services/Blockchain/HR.Blockchain.API/Dockerfile" "blockchain-api"
BuildAndDeploy "hr-messaging-api:latest" "src/Services/Messaging/HR.Messaging.API/Dockerfile" "messaging-api"
BuildAndDeploy "hr-gmail-api:latest" "src/Services/Messaging/HR.Messaging.API/Dockerfile-Gmail" "gmail-api"
BuildAndDeploy "hr-sms-api:latest" "src/Services/Messaging/HR.Messaging.API/Dockerfile-Sms" "sms-api"
BuildAndDeploy "hr-whatsapp-api:latest" "src/Services/Messaging/HR.Messaging.API/Dockerfile-WhatsApp" "whatsapp-api"
BuildAndDeploy "hr-telegram-api:latest" "src/Services/Messaging/HR.Messaging.API/Dockerfile-Telegram" "telegram-api"
BuildAndDeploy "hr-gateway:latest" "src/ApiGateways/HR.OcelotGateway/Dockerfile" "gateway"

Write-Host "ALL BUILDS AND DEPLOYS COMPLETED SUCCESSFULLY!"
