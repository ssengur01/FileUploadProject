#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

GRAFANA="http://10.42.0.9:3000"
AUTH="admin:admin123"
PROM="$GRAFANA/api/datasources/proxy/1/api/v1"

echo "=== ENDPOINT LABEL VALUES ==="
curl -s -u $AUTH "$PROM/label/endpoint/values" | python3 -c "import sys,json; d=json.load(sys.stdin); vals=d.get('data',[]); print(f'endpoint values ({len(vals)}):'); [print(f'  {v}') for v in vals[:30]]"

echo ""
echo "=== TOP ENDPOINTS BY COUNT ==="
curl -s -u $AUTH "$PROM/query?query=topk(20,sum%20by%20(controller,action,method,code)(http_request_duration_seconds_count))" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
for r in results:
    m = r['metric']
    val = r['value'][1]
    ctrl = m.get('controller','')
    act = m.get('action','')
    method = m.get('method','')
    code = m.get('code','')
    name = f'{ctrl}/{act}' if ctrl else '(health/metrics)'
    print(f'  {method:6s} [{code}] {name:40s} -> {val} istek')
"

echo ""
echo "=== CHECKING DEVICE LABEL ==="
curl -s -u $AUTH "$PROM/label/device/values" | python3 -c "import sys,json; d=json.load(sys.stdin); vals=d.get('data',[]); print(f'device labels: {vals}')"

echo ""
echo "=== GATEWAY POD STATUS ==="
kubectl get pods -n hr-system -l app=gateway --no-headers
