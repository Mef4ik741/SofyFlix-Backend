using AutoMapper;
using SofyFlix.Data.Models;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.Auth.API.Mapping
{
    public class AuthMappingProfile : Profile
    {
        public AuthMappingProfile()
        {
            // Register -> User
            CreateMap<RegisterRequestDTO, User>()
                .ForMember(d => d.Email,    opt => opt.MapFrom(s => s.Email))
                .ForMember(d => d.Username, opt => opt.MapFrom(s => s.Username))
                .ForMember(d => d.Name,     opt => opt.MapFrom(s => s.Name))
                .ForMember(d => d.Surname,  opt => opt.MapFrom(s => s.Surname))
                .ForMember(d => d.Password, opt => opt.MapFrom(s => s.Password));
        }
    }
}