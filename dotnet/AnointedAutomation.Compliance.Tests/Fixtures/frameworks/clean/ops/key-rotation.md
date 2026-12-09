# Key rotation

Data-encryption keys live in KMS and rotate every 90 days. Service credentials are stored in the secrets manager and
rotate on the same schedule. The last rotation and the operator who ran it are recorded in the operations log.
