#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

# Get gateway pod IP
GW_IP=$(kubectl get pod -n hr-system -l app=gateway -o jsonpath='{.items[0].status.podIP}' 2>/dev/null)
echo "Gateway IP: $GW_IP"

echo ""
echo "=== Check if Gateway has /metrics with device label ==="
curl -s "http://$GW_IP:8080/metrics" 2>/dev/null | head -5

echo ""
echo "=== Generating traffic with Desktop User-Agent ==="
for i in $(seq 1 10); do
  curl -s -o /dev/null -w "%{http_code} " -H "User-Agent: Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0" "http://$GW_IP:8080/health"
done
echo ""

echo "=== Generating traffic with Mobile User-Agent ==="
for i in $(seq 1 10); do
  curl -s -o /dev/null -w "%{http_code} " -H "User-Agent: Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) Mobile Safari/604.1" "http://$GW_IP:8080/health"
done
echo ""

echo "=== Generating traffic with Tablet User-Agent ==="
for i in $(seq 1 5); do
  curl -s -o /dev/null -w "%{http_code} " -H "User-Agent: Mozilla/5.0 (iPad; CPU OS 17_0 like Mac OS X) Safari/604.1" "http://$GW_IP:8080/health"
done
echo ""

echo ""
echo "=== Hit Identity API endpoints ==="
IDENTITY_IP=$(kubectl get pod -n hr-system -l app=identity-api -o jsonpath='{.items[0].status.podIP}' 2>/dev/null)
echo "Identity IP: $IDENTITY_IP"
curl -s -o /dev/null -w "Login: %{http_code}\n" -X POST -H "Content-Type: application/json" "http://$IDENTITY_IP:8080/api/auth/login" -d '{"email":"test@test.com","password":"test123"}'
curl -s -o /dev/null -w "Register: %{http_code}\n" -X POST -H "Content-Type: application/json" "http://$IDENTITY_IP:8080/api/auth/register" -d '{"email":"dummy@test.com","password":"dummy123","fullName":"Test"}'

echo ""
echo "=== Hit User API endpoints ==="
USER_IP=$(kubectl get pod -n hr-system -l app=user-api -o jsonpath='{.items[0].status.podIP}' 2>/dev/null)
echo "User IP: $USER_IP"
curl -s -o /dev/null -w "GetUsers: %{http_code}\n" "http://$USER_IP:8080/api/users"
curl -s -o /dev/null -w "UserProfile: %{http_code}\n" "http://$USER_IP:8080/api/users/profile"

echo ""
echo "=== Wait 15s for scrape cycle ==="
sleep 15

echo ""
echo "=== NOW CHECK DEVICE LABEL ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/label/device/values" | python3 -c "import sys,json; d=json.load(sys.stdin); vals=d.get('data',[]); print(f'device labels: {vals}')"

echo ""
echo "=== UPDATED CONTROLLER/ACTION DATA ==="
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
    name = f'{ctrl}/{act}' if ctrl else '(sağlık kontrolü)'
    print(f'  {method:6s} [{code}] {name:40s} -> {val} istek')
"
