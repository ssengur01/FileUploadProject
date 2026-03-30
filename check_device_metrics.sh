#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

echo "=== GATEWAY METRICS CHECK ==="
GW_IP=$(kubectl get pod -n hr-system -l app=gateway -o jsonpath='{.items[0].status.podIP}')
echo "Gateway IP: $GW_IP"
curl -s "http://$GW_IP:8080/metrics" | grep -E "http_request.*device" | head -5

echo ""
echo "=== IDENTITY METRICS CHECK ==="
ID_IP=$(kubectl get pod -n hr-system -l app=identity-api -o jsonpath='{.items[0].status.podIP}')
echo "Identity IP: $ID_IP"
curl -s "http://$ID_IP:8080/metrics" | grep -E "http_request.*device" | head -5

echo ""
echo "=== CONTROLLER/ACTION VALUES AFTER TRAFFIC ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/query?query=topk(20,sum%20by%20(controller,action,method,code)(http_request_duration_seconds_count))" | python3 -c "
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
    if ctrl:
        name = f'{ctrl}/{act}'
    else:
        name = 'Saglik Kontrolu'
    print(f'  {method:6s} [{code}] {name:40s} -> {val} istek')
"

echo ""
echo "=== ALL HTTP METRIC LABELS (first 3 series) ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/series?match[]=http_request_duration_seconds_count" | python3 -c "
import sys, json
d = json.load(sys.stdin)
series = d.get('data', [])
print(f'Total series: {len(series)}')
for s in series[:5]:
    print(f'  Labels: {list(s.keys())}')
    print(f'  Values: {s}')
    print()
"
