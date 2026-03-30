#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

echo "=== PROMETHEUS TARGETS ==="
curl -s -u admin:admin123 http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/targets | python3 -c "
import sys, json
d = json.load(sys.stdin)
ts = d['data']['activeTargets']
print(f'Total active targets: {len(ts)}')
for t in ts:
    job = t['labels'].get('job', '?')
    url = t.get('scrapeUrl', '?')
    health = t.get('health', '?')
    print(f'  {job:35s} {url:60s} {health}')
"

echo ""
echo "=== AVAILABLE METRICS (sample) ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/label/__name__/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
names = d.get('data', [])
dotnet = [n for n in names if 'http_request' in n or 'dotnet' in n or 'process_' in n or 'kube_pod' in n or 'container_' in n]
print(f'Total metric names: {len(names)}')
print(f'Relevant metrics ({len(dotnet)}):')
for m in sorted(dotnet)[:40]:
    print(f'  {m}')
"

echo ""
echo "=== HR-SYSTEM PODS ==="
kubectl get pods -n hr-system -o wide --no-headers
