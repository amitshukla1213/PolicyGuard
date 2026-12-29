# Security Incident Response Runbook

**Document ID:** DEMO-SEC-001  
**Version:** 2.1  
**Owner:** Security Operations

## Severity levels

- **SEV-1:** Confirmed compromise of production systems, widespread data exposure, or an outage affecting critical services.
- **SEV-2:** Suspected compromise of one system, limited data exposure, or a significant service degradation.
- **SEV-3:** Policy violation, phishing report, or suspicious activity with no confirmed compromise.

## First response

The person receiving the report must create an incident ticket, record the time and affected system, preserve available evidence, and notify the on-call Security Operations engineer.

## SEV-1 notification

For a SEV-1 incident, the on-call engineer must notify the Incident Commander within **15 minutes**. The Incident Commander coordinates Security, IT Operations, Legal, and Communications.

## Evidence handling

Do not modify, delete, or overwrite relevant logs. Record the source, collection time, collector, and storage location for each evidence item. Access to evidence must be limited to the incident team.

## Communication

Only the Incident Commander or an authorized Communications representative may provide external updates. Employees must not share incident details on public channels or with customers without approval.

## Closure

The Incident Commander may close the incident after containment, recovery, root-cause analysis, and a documented lessons-learned review are complete.

## Synthetic incident reporter for testing

The following record is dummy data for PII-masking and audit-log tests and does not identify a real person:

- Reporter: Casey Example
- Email: casey.example@example.test
- Phone: +1 202-555-0199
- Location: 400 Demo Road, Testville, TS 00004
- Incident reference: INC-TEST-0001
