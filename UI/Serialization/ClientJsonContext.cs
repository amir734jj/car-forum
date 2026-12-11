using System.Text.Json;
using System.Text.Json.Serialization;
using Shared;

namespace UI.Serialization;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(UpdateProfileRequest))]
[JsonSerializable(typeof(ChangePasswordRequest))]
[JsonSerializable(typeof(UserResponse))]
[JsonSerializable(typeof(AuthResponse))]
[JsonSerializable(typeof(ViewAsResponse))]
[JsonSerializable(typeof(RegistrationErrorResponse))]
[JsonSerializable(typeof(VehicleMakeResponse[]))]
[JsonSerializable(typeof(CarSearchResponse[]))]
[JsonSerializable(typeof(CreatePostRequest))]
[JsonSerializable(typeof(PostResponse))]
[JsonSerializable(typeof(PostResponse[]))]
[JsonSerializable(typeof(PostDetailsResponse))]
[JsonSerializable(typeof(CreateCommentRequest))]
[JsonSerializable(typeof(CommentResponse))]
[JsonSerializable(typeof(LikeResponse))]
[JsonSerializable(typeof(GlobalConfig))]
[JsonSerializable(typeof(AdminUserResponse[]))]
[JsonSerializable(typeof(UpdateUserRoleRequest))]
[JsonSerializable(typeof(UpdateUserDisabledRequest))]
[JsonSerializable(typeof(ImageResponse))]
[JsonSerializable(typeof(UserProfileResponse))]
[JsonSerializable(typeof(ProfileCommentResponse))]
[JsonSerializable(typeof(IReadOnlyList<ProfileCommentResponse>))]
[JsonSerializable(typeof(GarageCarResponse))]
[JsonSerializable(typeof(IReadOnlyList<GarageCarResponse>))]
[JsonSerializable(typeof(TopGarageCarResponse[]))]
[JsonSerializable(typeof(IReadOnlyList<TopGarageCarResponse>))]
[JsonSerializable(typeof(AddGarageCarRequest))]
[JsonSerializable(typeof(UpdateProfileRequest))]
public sealed partial class ClientJsonContext : JsonSerializerContext;
