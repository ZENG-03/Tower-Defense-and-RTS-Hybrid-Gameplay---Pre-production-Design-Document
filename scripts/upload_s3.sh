#!/usr/bin/env bash
# upload_s3.sh
# 用途：生成 checksums，上传 Addressables 目录到 S3，并上传 latest.json；可选执行 CloudFront invalidation。
# 依赖：awscli, sha256sum
# 使用：./upload_s3.sh <local_build_dir> <s3_bucket> <s3_prefix> <version> [cloudfront_distribution_id]

set -e

# 本脚本主要变量说明：
# LOCAL_DIR: 本地构建输出目录（默认为 AddressablesData）
# S3_BUCKET: 目标 S3 桶（必填）
# S3_PREFIX: 在桶下的前缀（默认 addressables）
# VERSION: 本次上传版本标识（默认时间戳）
# CLOUDFRONT_DIST: 可选，若提供则对 latest.json 进行 CloudFront invalidation

LOCAL_DIR=${1:-AddressablesData}
S3_BUCKET=${2:?s3 bucket required}
S3_PREFIX=${3:-addressables}
VERSION=${4:-$(date +%Y%m%d%H%M%S)}
CLOUDFRONT_DIST=${5:-}
AWS_REGION=${AWS_REGION:-us-east-1}

if [ ! -d "$LOCAL_DIR" ]; then
  echo "Local build dir not found: $LOCAL_DIR"
  exit 1
fi

echo "Generating checksums..."
CHECKSUM_FILE="checksums_${VERSION}.sha256"
# 进入目录，计算所有文件的 sha256，并把结果写到根目录下的 checksums 文件
pushd "$LOCAL_DIR" > /dev/null
find . -type f -print0 | xargs -0 sha256sum > "../$CHECKSUM_FILE"
popd > /dev/null

echo "Uploading files to s3://$S3_BUCKET/$S3_PREFIX/$VERSION/ ..."
# 同步上传并设置公共读取权限与长缓存头（适用于内容寻址资源）
aws s3 sync "$LOCAL_DIR" "s3://$S3_BUCKET/$S3_PREFIX/$VERSION/" --acl public-read --delete --region "$AWS_REGION" --cache-control "max-age=31536000,immutable"

echo "Uploading checksums file..."
aws s3 cp "$CHECKSUM_FILE" "s3://$S3_BUCKET/$S3_PREFIX/$VERSION/checksums.sha256" --acl public-read --content-type text/plain --region "$AWS_REGION"

LATEST_JSON="latest.json"
# 生成一个简短的 latest.json，供客户端或部署系统查询最新版本
echo "{\"version\": \"$VERSION\", \"uploaded_at\": \"$(date -u +%Y-%m-%dT%H:%M:%SZ)\"}" > "$LATEST_JSON"
aws s3 cp "$LATEST_JSON" "s3://$S3_BUCKET/$S3_PREFIX/latest.json" --acl public-read --content-type application/json --region "$AWS_REGION"

if [ -n "$CLOUDFRONT_DIST" ]; then
  echo "Creating CloudFront invalidation for /$S3_PREFIX/latest.json ..."
  aws cloudfront create-invalidation --distribution-id "$CLOUDFRONT_DIST" --paths "/$S3_PREFIX/latest.json"
fi

echo "Upload complete. Remote path: s3://$S3_BUCKET/$S3_PREFIX/$VERSION/"

# cleanup 本地临时文件
rm -f "$CHECKSUM_FILE" "$LATEST_JSON"

exit 0
