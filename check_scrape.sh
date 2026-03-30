#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

echo "=== PROMETHEUS CONFIG ==="
kubectl get configmap -n monitoring prometheus-server -o yaml | grep -A30 "kubernetes-pods"

echo ""
echo "=== CHECKING IF PODS HAVE SCRAPE ANNOTATIONS ==="
kubectl get pods -n hr-system -o custom-columns='POD:.metadata.name,SCRAPE:.metadata.annotations.prometheus\.io/scrape,PORT:.metadata.annotations.prometheus\.io/port,PATH:.metadata.annotations.prometheus\.io/path' 2>/dev/null

echo ""
echo "=== TESTING IDENTITY API METRICS ENDPOINT ==="
IDENTITY_IP=$(kubectl get pod -n hr-system -l app=identity-api -o jsonpath='{.items[0].status.podIP}' 2>/dev/null)
echo "Identity Pod IP: $IDENTITY_IP"
if [ -n "$IDENTITY_IP" ]; then
    curl -s --connect-timeout 3 http://$IDENTITY_IP:8080/metrics | head -20
fi
