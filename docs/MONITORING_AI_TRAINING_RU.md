# Monitoring AI: обучение, парсинг и корреляция логов

## Что уже реализовано в backend
- Многоформатный parsing pipeline:
  - Cisco (IOS/IOS-XE/NX-OS/ASA/FTD)
  - Huawei (VRP/CloudEngine/USG)
  - Fortinet (KV-логи FortiOS)
  - Palo Alto (CSV/PAN-OS)
  - Juniper (Junos/RT_FLOW/RPD/UI)
  - MikroTik (RouterOS topics)
  - Windows EventLog
  - Linux syslog
  - CEF (Common Event Format)
  - JSON logs
  - Generic syslog fallback
- AI-анализ:
  - вендорные playbook (`playbook-*-v2`)
  - эвристический fallback (`heuristic-v3`)
  - внешняя LLM-модель (`openai-compatible`)
  - гибридный режим (`hybrid`) с merge по confidence
- Self-learning:
  - endpoint `POST /api/v1/logs/feedback`
  - таблицы PostgreSQL: `logs.ai_feedback`, `logs.learned_patterns`
  - применение обученных шаблонов на этапе ingest
- Корреляция с IPAM:
  - по имени устройства
  - по IP/DNS
  - с confidence + strategy

## Детализация по вендорам
- Cisco:
  - `%FACILITY-SEV-MNEMONIC` и `%ASA-SEV-CODE`
  - извлечение interface/peer/user/src/dst/ports/protocol/action
  - типы событий: interface, routing, security, vpn, asa
- Huawei:
  - `%%MODULE/SEV/EVENT`
  - извлечение module/event/index/interface/peer/vrf
  - типы событий: interface, bgp, ospf, mpls, vpn, security
- Fortinet:
  - `key=value` парсинг (type/subtype/action/logid/src/dst/policy/user/session)
  - типы: traffic, utm, system, vpn, security
- Palo Alto:
  - CSV-парсинг TRAFFIC/THREAT/SYSTEM/CONFIG/GLOBALPROTECT
  - eventCode с subtype/action, теги action/src/dst/app/rule
- Juniper:
  - `RT_FLOW_*`, `RPD_*`, `CHASSISD_*`, `UI_*`, `RT_IDS_*`
  - типы: security/routing/platform/auth
- MikroTik:
  - topics (`firewall,routing,ipsec,...`), извлечение interface
  - типы: firewall/routing/ipsec/system
- Прочие:
  - Windows EventID (4624/4625/4688/4720/1102 и др.)
  - Linux sshd/sudo/kernel/systemd
  - CEF и JSON как универсальные форматы

## Режим AI в конфиге
- `LogAnalytics:AI:Provider = hybrid`
- `LogAnalytics:AI:Endpoint = <OpenAI-compatible endpoint>`
- `LogAnalytics:AI:ApiKey = <secret>`
- `LogAnalytics:AI:Model = <model-id>`

Если внешняя модель недоступна, система автоматически продолжает работу на playbook + heuristics.

## Целевая стратегия обучения
1. Собирать сырой лог + нормализованный event (eventCode/vendor/parser/tags/correlation/aiInsight).
2. Размечать ошибки AI через `feedback`.
3. Усиливать `learned_patterns` на основе подтверждённых оператором правок.
4. Периодически обновлять playbook под новые сигнатуры вендоров.
5. Контролировать метрики:
   - Precision/Recall/F1 по категориям
   - доля событий с успешной корреляцией с IPAM
   - доля low-confidence событий
