#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

# List of deployments to patch
DEPLOYMENTS=(
  "blockchain-api"
  "fileupload-api"
  "gateway"
  "gmail-api"
  "identity-api"
  "metadata-api"
  "notification-api"
  "sms-api"
  "telegram-api"
  "user-api"
  "whatsapp-api"
)

for dep in "${DEPLOYMENTS[@]}"; do
  echo "Patching deployment: $dep"
  kubectl patch deployment "$dep" -n hr-system -p '{"spec":{"template":{"metadata":{"annotations":{"prometheus.io/scrape":"true","prometheus.io/port":"8080"}}}}}'
done

echo "Patching complete."
