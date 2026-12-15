# Build environment for the Anthropic OSS scanner (https://github.com/anthropics/oss-scanner).
# The scanner builds this image with the repository root as build context. Network access is only available
# during this build, so every dependency needed to build and test is restored here.
FROM mcr.microsoft.com/dotnet/sdk:10.0

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true \
    NUGET_XMLDOC_MODE=skip \
    MSBUILDDISABLENODEREUSE=1 \
    CI=true

RUN apt-get update && apt-get install -y --no-install-recommends curl git \
    && rm -rf /var/lib/apt/lists/*

# The libraries multi-target net10.0/net9.0/net8.0; the tests need the matching runtimes.
RUN curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh \
    && bash /tmp/dotnet-install.sh --runtime aspnetcore --channel 9.0 --install-dir /usr/share/dotnet \
    && bash /tmp/dotnet-install.sh --runtime aspnetcore --channel 8.0 --install-dir /usr/share/dotnet \
    && rm /tmp/dotnet-install.sh

# scanner contract: the checkout lives inside the image, at /src
COPY . /src
WORKDIR /src

RUN dotnet restore dotnet/Nexplore.Practices.sln -p:NuGetAudit=false \
    && dotnet build dotnet/Nexplore.Practices.sln --no-restore --configuration Debug --disable-build-servers \
    && dotnet build-server shutdown

RUN chmod +x .oss-scanner/practices-test-dotnet \
    && ln -s /src/.oss-scanner/practices-test-dotnet /usr/local/bin/practices-test-dotnet

# A red baseline fails the build, so primary_contact is notified and the auditor never starts from failing tests.
RUN timeout 900 practices-test-dotnet --verbosity minimal && dotnet build-server shutdown

CMD ["bash"]
